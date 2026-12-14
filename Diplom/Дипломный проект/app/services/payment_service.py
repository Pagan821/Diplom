from yookassax import AsyncYooKassa
from app.config import settings

class PaymentService:
    def __init__(self):
        self.kassa = AsyncYooKassa(
            shop_id=settings.yookassa_shop_id,
            secret_key=settings.yookassa_secret_key,
        )

    async def create_payment(self, amount: float, description: str, return_url: str, metadata: dict):
        """Создать платёж и вернуть объект с confirmation_url"""
        payment = await self.kassa.payments.create({
            "amount": {"value": f"{amount:.2f}", "currency": "RUB"},
            "confirmation": {
                "type": "redirect",
                "return_url": return_url,
            },
            "capture": True,
            "description": description,
            "metadata": metadata,
        })
        return payment

    async def get_payment(self, payment_id: str):
        """Получить статус платежа"""
        return await self.kassa.payments.get(payment_id)