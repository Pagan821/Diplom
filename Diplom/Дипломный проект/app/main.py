from fastapi import FastAPI
from contextlib import asynccontextmanager
from app.database import engine, Base
from app.api import subscription

@asynccontextmanager
async def lifespan(app: FastAPI):
    async with engine.begin() as conn:
        await conn.run_sync(Base.metadata.create_all)
    yield

app = FastAPI(title="Multi-Cinema Subscription Module", lifespan=lifespan, debug=True)
app.include_router(subscription.router)