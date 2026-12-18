import os
from datetime import date, timedelta
from typing import List, Optional

import pymysql
from dotenv import load_dotenv
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field

load_dotenv()

CATEGORIES = ["breathing", "exercise", "medication", "diet"]

app = FastAPI(title="HeartVillage API")


def connect():
    return pymysql.connect(
        host=os.getenv("DB_HOST", "127.0.0.1"),
        port=int(os.getenv("DB_PORT", "3306")),
        user=os.getenv("DB_USER", "root"),
        password=os.getenv("DB_PASSWORD", ""),
        database=os.getenv("DB_NAME", "heartvillage"),
        charset="utf8mb4",
        cursorclass=pymysql.cursors.DictCursor,
        autocommit=False,
    )


class ScoreRecord(BaseModel):
    category: str
    date: str
    hasAccuracy: bool = False
    accuracy: float = 0.0


class SyncRequest(BaseModel):
    name: str = Field(default="플레이어", max_length=50)
    heartPoints: int = 0
    records: List[ScoreRecord] = []


def category_score(rows, today: date):
    days = set()
    accuracy: Optional[float] = None
    for r in rows:
        d = r["record_date"]
        if d > today:
            continue
        days.add(d)
        if d == today and r["accuracy"] is not None:
            accuracy = max(accuracy or 0.0, min(100.0, max(0.0, r["accuracy"])))
    completed = sum(1 for i in range(7) if today - timedelta(days=i) in days)
    cursor = today if today in days else today - timedelta(days=1)
    streak = 0
    while streak < 7 and cursor in days:
        streak += 1
        cursor -= timedelta(days=1)
    score = (accuracy or 0.0) * 0.4 + completed / 7 * 100 * 0.35 + streak / 7 * 100 * 0.25
    return {
        "accuracy": accuracy,
        "recordedDays": completed,
        "streakDays": streak,
        "score": round(score, 1),
    }


def weather(score: float) -> str:
    if score >= 90:
        return "Sunny"
    if score >= 70:
        return "Clear"
    if score >= 50:
        return "Cloudy"
    return "Rainy"


@app.get("/health")
def health():
    with connect() as conn, conn.cursor() as cur:
        cur.execute("SELECT 1 AS ok")
        return {"ok": cur.fetchone()["ok"] == 1}


@app.put("/players/{player_id}/sync")
def sync(player_id: str, body: SyncRequest):
    if not 8 <= len(player_id) <= 36:
        raise HTTPException(400, "invalid player id")
    saved = 0
    with connect() as conn:
        try:
            with conn.cursor() as cur:
                cur.execute(
                    "INSERT INTO players (id, name, heart_points) VALUES (%s, %s, %s) "
                    "ON DUPLICATE KEY UPDATE name = VALUES(name), heart_points = VALUES(heart_points)",
                    (player_id, body.name, max(0, body.heartPoints)),
                )
                for r in body.records:
                    if r.category not in CATEGORIES:
                        continue
                    try:
                        d = date.fromisoformat(r.date)
                    except ValueError:
                        continue
                    acc = min(100.0, max(0.0, r.accuracy)) if r.hasAccuracy else None
                    cur.execute(
                        "INSERT INTO daily_scores (player_id, category, record_date, accuracy) "
                        "VALUES (%s, %s, %s, %s) ON DUPLICATE KEY UPDATE accuracy = VALUES(accuracy)",
                        (player_id, r.category, d, acc),
                    )
                    saved += 1
            conn.commit()
        except Exception:
            conn.rollback()
            raise
    return {"playerId": player_id, "savedRecords": saved}


@app.get("/players/{player_id}/summary")
def summary(player_id: str, day: Optional[str] = None):
    today = date.fromisoformat(day) if day else date.today()
    with connect() as conn, conn.cursor() as cur:
        cur.execute("SELECT id, name, heart_points, updated_at FROM players WHERE id = %s", (player_id,))
        player = cur.fetchone()
        if player is None:
            raise HTTPException(404, "player not found")
        cur.execute(
            "SELECT category, record_date, accuracy FROM daily_scores "
            "WHERE player_id = %s AND record_date BETWEEN %s AND %s",
            (player_id, today - timedelta(days=13), today),
        )
        rows = cur.fetchall()
    categories = {c: category_score([r for r in rows if r["category"] == c], today) for c in CATEGORIES}
    overall = round(sum(v["score"] for v in categories.values()) / 4)
    return {
        "player": {"id": player["id"], "name": player["name"], "heartPoints": player["heart_points"]},
        "date": today.isoformat(),
        "categories": categories,
        "selfManagementScore": overall,
        "weather": weather(overall),
    }


@app.get("/players")
def players():
    with connect() as conn, conn.cursor() as cur:
        cur.execute("SELECT id, name, heart_points, updated_at FROM players ORDER BY updated_at DESC")
        return cur.fetchall()