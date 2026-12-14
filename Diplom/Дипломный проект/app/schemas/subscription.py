from pydantic import BaseModel
from uuid import UUID
from datetime import datetime

class PlanOut(BaseModel):
    id: UUID
    name: str
    price: float
    duration_days: int
    description: str | None

    class Config:
        from_attributes = True

class SubscriptionOut(BaseModel):
    id: UUID
    plan_id: UUID
    status: str
    start_date: datetime | None
    end_date: datetime | None
    auto_renew: bool

    class Config:
        from_attributes = True

class SubscribeRequest(BaseModel):
    plan_id: UUID

class PaymentOut(BaseModel):
    id: UUID
    amount: float
    status: str
    payment_date: datetime
    transaction_id: str | None

    class Config:
        from_attributes = True