from datetime import datetime, timedelta
from uuid import UUID
from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession
from app.models.subscription import SubscriptionPlan, UserSubscription
from app.models.payment import Payment
from app.services.payment_service import PaymentService
from app.config import settings

class SubscriptionService:
    def __init__(self, db: AsyncSession):
        self.db = db
        self.payment_service = PaymentService()

    async def get_plans(self):
        result = await self.db.execute(select(SubscriptionPlan).where(SubscriptionPlan.is_active == True))
        return result.scalars().all()

    async def create_subscription(self, user_id: UUID, plan_id: UUID):
        """Создать подписку и запись об ожидающем платеже, вернуть ссылку на оплату"""
        # Получаем тариф
        plan = await self.db.get(SubscriptionPlan, plan_id)
        if not plan:
            raise ValueError("Тариф не найден")

        # Создаём запись подписки (начальный статус — inactive)
        subscription = UserSubscription(
            user_id=user_id,
            plan_id=plan_id,
            status="inactive",
        )
        self.db.add(subscription)
        await self.db.flush()

        # Создаём запись о платеже
        payment = Payment(
            subscription_id=subscription.id,
            amount=plan.price,
            status="pending",
        )
        self.db.add(payment)
        await self.db.flush()

        # Вызываем ЮKassa для создания платежа
        return_url = f"{settings.base_url}/subscription/callback?subscription_id={subscription.id}"
        yk_payment = await self.payment_service.create_payment(
            amount=float(plan.price),
            description=f"Подписка: {plan.name}",
            return_url=return_url,
            metadata={"subscription_id": str(subscription.id), "user_id": str(user_id)},
        )

        # Сохраняем transaction_id
        payment.transaction_id = yk_payment.id
        await self.db.commit()

        return {
            "subscription_id": str(subscription.id),
            "payment_id": yk_payment.id,
            "confirmation_url": yk_payment.confirmation_url,
        }

    async def confirm_payment(self, subscription_id: UUID, payment_id: str):
        """Обратный вызов после оплаты: подтвердить платёж и активировать подписку"""
        subscription = await self.db.get(UserSubscription, subscription_id)
        if not subscription:
            raise ValueError("Подписка не найдена")

        # Запрашиваем статус платежа в ЮKassa
        yk_payment = await self.payment_service.get_payment(payment_id)
        if yk_payment.status != "succeeded":
            return {"status": "payment_not_succeeded"}

        # Обновляем запись о платеже
        result = await self.db.execute(
            select(Payment).where(Payment.transaction_id == payment_id)
        )
        payment = result.scalar_one_or_none()
        if payment:
            payment.status = "succeeded"

        # Активируем подписку
        plan = await self.db.get(SubscriptionPlan, subscription.plan_id)
        now = datetime.utcnow()
        subscription.status = "active"
        subscription.start_date = now
        subscription.end_date = now + timedelta(days=plan.duration_days)

        await self.db.commit()
        return {"status": "activated", "end_date": subscription.end_date.isoformat()}

    async def cancel_subscription(self, subscription_id: UUID, user_id: UUID):
        """Отменить подписку (отключить автопродление)"""
        subscription = await self.db.get(UserSubscription, subscription_id)
        if not subscription or subscription.user_id != user_id:
            raise ValueError("Подписка не найдена или нет прав на операцию")

        subscription.auto_renew = False
        subscription.status = "cancelled"
        await self.db.commit()
        return {"status": "cancelled"}

    async def renew_subscription(self, subscription_id: UUID, user_id: UUID):
        """Ручное продление: создать новый платёж"""
        subscription = await self.db.get(UserSubscription, subscription_id)
        if not subscription or subscription.user_id != user_id:
            raise ValueError("Подписка не найдена или нет прав на операцию")

        plan = await self.db.get(SubscriptionPlan, subscription.plan_id)
        payment = Payment(
            subscription_id=subscription.id,
            amount=plan.price,
            status="pending",
        )
        self.db.add(payment)
        await self.db.flush()

        return_url = f"{settings.base_url}/subscription/callback?subscription_id={subscription.id}"
        yk_payment = await self.payment_service.create_payment(
            amount=float(plan.price),
            description=f"Продление: {plan.name}",
            return_url=return_url,
            metadata={"subscription_id": str(subscription.id), "type": "renewal"},
        )
        payment.transaction_id = yk_payment.id
        await self.db.commit()

        return {"confirmation_url": yk_payment.confirmation_url}