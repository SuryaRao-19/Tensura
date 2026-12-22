using System;
using System.Collections.Generic;

namespace TempestOrigins.Core
{
    public readonly struct AabbObstacle
    {
        public float MinX { get; }
        public float MinY { get; }
        public float MaxX { get; }
        public float MaxY { get; }

        public AabbObstacle(float centerX, float centerY, float halfW, float halfH)
        {
            MinX = centerX - halfW;
            MaxX = centerX + halfW;
            MinY = centerY - halfH;
            MaxY = centerY + halfH;
        }
    }

    /// <summary>
    /// Pure C# 9 circle-vs-AABB sliding collision resolver so Rimuru and enemies
    /// slide cleanly around the Rest Shrine, built Stronghold buildings, and props.
    /// </summary>
    public static class RoomCollision
    {
        public static Vec2 Resolve(Vec2 pos, float radius, IReadOnlyList<AabbObstacle> obstacles, float minX, float maxX, float minY, float maxY)
        {
            float x = pos.X;
            float y = pos.Y;

            if (obstacles != null)
            {
                for (int i = 0; i < obstacles.Count; i++)
                {
                    var b = obstacles[i];
                    float closestX = Math.Max(b.MinX, Math.Min(x, b.MaxX));
                    float closestY = Math.Max(b.MinY, Math.Min(y, b.MaxY));
                    float dx = x - closestX;
                    float dy = y - closestY;
                    float distSq = dx * dx + dy * dy;

                    if (distSq >= radius * radius)
                        continue;

                    if (distSq > 1e-6f)
                    {
                        float dist = (float)Math.Sqrt(distSq);
                        float push = radius - dist;
                        x += (dx / dist) * push;
                        y += (dy / dist) * push;
                    }
                    else
                    {
                        // Center sits inside the box — push out along shallowest axis.
                        float left = Math.Abs(x - b.MinX);
                        float right = Math.Abs(b.MaxX - x);
                        float bottom = Math.Abs(y - b.MinY);
                        float top = Math.Abs(b.MaxY - y);
                        float m = Math.Min(Math.Min(left, right), Math.Min(bottom, top));
                        if (m == left) x = b.MinX - radius;
                        else if (m == right) x = b.MaxX + radius;
                        else if (m == bottom) y = b.MinY - radius;
                        else y = b.MaxY + radius;
                    }
                }
            }

            x = Math.Max(minX, Math.Min(maxX, x));
            y = Math.Max(minY, Math.Min(maxY, y));
            return new Vec2(x, y);
        }
    }
}
