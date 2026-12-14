from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.ext.asyncio import AsyncSession
from uuid import UUID
from app.database import get_db
from app.services.subscription_service import SubscriptionService
from app.schemas.subscription import PlanOut, SubscriptionOut, SubscribeRequest, PaymentOut

router = APIRouter(prefix="/api/v1/subscription", tags=["subscription"])

@router.get("/plans", response_model=list[PlanOut])
async def get_plans(db: AsyncSession = Depends(get_db)):
    service = SubscriptionService(db)
    return await service.get_plans()

@router.post("/subscribe")
async def subscribe(
    req: SubscribeRequest,
    user_id: UUID,  # в реальном проекте берётся из JWT
    db: AsyncSession = Depends(get_db),
):
    service = SubscriptionService(db)
    try:
        result = await service.create_subscription(user_id, req.plan_id)
        return result
    except ValueError as e:
        raise HTTPException(status_code=400, detail=str(e))

@router.get("/callback")
async def payment_callback(
    subscription_id: UUID,
    payment_id: str,
    db: AsyncSession = Depends(get_db),
):
    """Обратный вызов после оплаты (также может вызываться через webhook)"""
    service = SubscriptionService(db)
    try:
        result = await service.confirm_payment(subscription_id, payment_id)
        return result
    except ValueError as e:
        raise HTTPException(status_code=400, detail=str(e))

@router.post("/{subscription_id}/cancel")
async def cancel(
    subscription_id: UUID,
    user_id: UUID,
    db: AsyncSession = Depends(get_db),
):
    service = SubscriptionService(db)
    try:
        return await service.cancel_subscription(subscription_id, user_id)
    except ValueError as e:
        raise HTTPException(status_code=400, detail=str(e))

@router.post("/{subscription_id}/renew")
async def renew(
    subscription_id: UUID,
    user_id: UUID,
    db: AsyncSession = Depends(get_db),
):
    service = SubscriptionService(db)
    try:
        return await service.renew_subscription(subscription_id, user_id)
    except ValueError as e:
        raise HTTPException(status_code=400, detail=str(e))