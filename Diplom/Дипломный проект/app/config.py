from pydantic_settings import BaseSettings

class Settings(BaseSettings):
    database_url: str
    yookassa_shop_id: str
    yookassa_secret_key: str
    base_url: str = "http://localhost:8000"

    class Config:
        env_file = ".env"

settings = Settings()