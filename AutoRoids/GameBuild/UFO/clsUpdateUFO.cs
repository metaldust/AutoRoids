using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.Geometry;
using AutoRoids.GameBuild.GetPoints;
using AutoRoids.GameLoop.Collision;
using AutoRoids.GameLoop.Fire;
using AutoRoids.Sound;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace AutoRoids.GameBuild.UFO
{
    using AutoRoids.GameBuild.CreateLevel;

    internal static class clsUpdateUFO
    {
        private const string BlockName = "AutoRoids-UFO";
        private const int UFOColor = 3;
        private const int SpawnDelay = 15000;
        private const int FireDelay = 1400;
        private const int DirectionDelay = 1200;
        private static readonly List<Point2d> Border = new clsGetPointsBorder().GetBorder(1, true);
        private static readonly Random Random = clsCreatePoints._random;
        private static readonly Stopwatch clock = new Stopwatch();
        private static EngineRock ufo;
        private static bool small;
        private static bool? requestedSmall;
        private static Point2d previousOrigin;
        private static Point2d unwrappedOrigin;
        private static bool leavingScreen;
        private static bool spawnedThisFrame;
        private static int horizontalDirection;
        private static int verticalDirection;
        private static double spawnTime;
        private static double fireTime;
        private static double directionTime;

        internal static bool IsActive => ufo != null;
        internal static bool IsSpawnPending => requestedSmall.HasValue;
        internal static bool IsSmall => small;

        // Releases the UFO and resets all spawn and timing state.
        internal static void Reset(Transaction transaction, Database database)
        {
            Release(transaction, database);
            new clsCacheGetTrim(transaction, database, "UFO").HideRemaining();
            spawnTime = 0;
            fireTime = 0;
            directionTime = 0;
            requestedSmall = null;
            clock.Reset();
            if (StaticRock.lstBullets != null)
                StaticRock.lstBullets.RemoveAll(bullet => bullet.isEnemy);
        }

        // Drops the UFO and pending spawn without touching the drawing, which may already be closed.
        internal static void Abandon()
        {
            ufo = null;
            leavingScreen = false;
            spawnTime = 0;
            fireTime = 0;
            directionTime = 0;
            requestedSmall = null;
            clock.Reset();
        }

        // Stops the UFO timing clock.
        internal static void Pause()
        {
            clock.Stop();
        }

        // Resumes UFO timing after a game pause.
        internal static void Resume()
        {
            if (ufo != null || requestedSmall.HasValue ||
                (StaticRock.lstEngineRock != null && StaticRock.lstEngineRock.Count > 0))
                clock.Start();
        }

        // Requests a UFO spawn with the specified size type.
        internal static void RequestSpawn(bool isSmall)
        {
            requestedSmall = isSmall;
        }

        // Advances UFO spawning, movement, firing, and collision state.
        internal static void Update(Transaction transaction, Database database, BlockTable blocks)
        {
            double elapsed = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            spawnedThisFrame = false;
            if (requestedSmall.HasValue)
            {
                bool isSmall = requestedSmall.Value;
                Release(transaction, database);
                Spawn(transaction, database, blocks, isSmall);
                requestedSmall = null;
                spawnedThisFrame = true;
                elapsed = 0;
            }
            else if (ufo == null)
            {
                if (StaticRock.lstEngineRock.Count == 0)
                    return;
                spawnTime += elapsed;
                if (spawnTime < SpawnDelay)
                    return;
                Spawn(transaction, database, blocks, Random.Next(2) == 0);
                spawnedThisFrame = true;
                elapsed = 0;
            }

            directionTime += elapsed;
            if (directionTime >= DirectionDelay)
            {
                directionTime = 0;
                verticalDirection = Random.Next(-1, 2);
            }

            double distance = 10.0 * elapsed / 16.0;
            Point2d position = ufo.ptBlockOrigin;
            previousOrigin = position;
            double x = position.X + horizontalDirection * distance;
            double y = position.Y + verticalDirection * distance * 0.6;
            unwrappedOrigin = new Point2d(x, y);
            double halfHeight = 24 * ufo.dblScale;
            if (y - halfHeight > Border[2].Y)
                y = Border[0].Y - halfHeight;
            else if (y + halfHeight < Border[0].Y)
                y = Border[2].Y + halfHeight;
            ufo.ptBlockOrigin = new Point2d(x, y);

            double halfWidth = (ufo.lstBoundingBox[2].X - ufo.lstBoundingBox[0].X) / 2;
            leavingScreen = (horizontalDirection > 0 && x - halfWidth > Border[2].X) ||
                            (horizontalDirection < 0 && x + halfWidth < Border[0].X);

            new clsUpdateMatrix().UpdateMatrix(ref ufo);
            if (leavingScreen)
                return;
            fireTime += elapsed;
            if (fireTime >= FireDelay)
            {
                fireTime = 0;
                double angle = Random.NextDouble() * 360;
                if (small && !StaticRock.engineShip.bolExplode)
                    angle = GetWrappedAim(ufo.ptBlockOrigin, StaticRock.engineShip.ptBlockOrigin);
                Point2d bulletOrigin = clsFireBullets.WrapEnemyBullet(ufo.ptBlockOrigin, Border);
                EngineBullet bullet = new EngineBullet(bulletOrigin, angle)
                {
                    isEnemy = true,
                    intColor = UFOColor
                };
                StaticRock.lstBullets.Add(bullet);
                if (OperatingSystem.IsWindows())
                    clsBulletSound.PlayBullet();
            }
        }

        // Calculates an aim angle along the shortest wrapped path to the target.
        internal static double GetWrappedAim(Point2d origin, Point2d target)
        {
            double width = Border[2].X - Border[0].X;
            double height = Border[2].Y - Border[0].Y;
            double dx = target.X - origin.X;
            double dy = target.Y - origin.Y;
            dx -= Math.Round(dx / width, MidpointRounding.ToEven) * width;
            dy -= Math.Round(dy / height, MidpointRounding.ToEven) * height;
            return Math.Atan2(dy, dx) * 180.0 / Math.PI;
        }

        // Checks UFO interactions with rocks, bullets, and the ship.
        internal static long CheckCollisions(Transaction transaction, Database database, BlockTable blocks, bool shieldActive, int movedRockCount)
        {
            EngineShip ship = StaticRock.engineShip;
            long points = 0;
            foreach (EngineBullet bullet in StaticRock.lstBullets)
            {
                if (bullet.hasHit)
                    continue;
                if (!bullet.isEnemy && ufo != null && HitsPolygon(bullet, ufo.lstMatrix3d, false))
                {
                    bullet.dblTraveled = bullet.dblMaxTravel;
                    bullet.hasHit = true;
                    points = small ? 1000 : 200;
                    Explode(transaction, database);
                }
                else if (bullet.isEnemy && !ship.bolExplode && !shieldActive &&
                         HitsPolygon(bullet, ship.lstLstMatrix3dShip[0], true))
                {
                    bullet.dblTraveled = bullet.dblMaxTravel;
                    bullet.hasHit = true;
                    ExplodeShip(ship);
                }
            }

            if (ufo == null)
                return points;

            clsGetIntersection intersection = new clsGetIntersection();
            clsGetBoundingBox bounding = new clsGetBoundingBox();
            if (!ship.bolExplode && !shieldActive &&
                bounding.BoundingBoxesOverlap(ufo.lstBoundingBox, ship.lstLstBoundingBoxShip[0]) &&
                intersection.PolygonsOverlap(ufo.lstMatrix3d, ship.lstLstMatrix3dShip[0]))
            {
                ExplodeShip(ship);
                Explode(transaction, database, false);
                return points;
            }

            for (int i = StaticRock.lstEngineRock.Count - 1; i >= 0; i--)
            {
                EngineRock rock = StaticRock.lstEngineRock[i];
                if (!rock.bolExploded && UFOHitsRock(rock, intersection, bounding, i < movedRockCount && !spawnedThisFrame))
                {
                    new clsFireCollision().ExplodeRock(transaction, database, blocks, rock, i,
                                                        ufo.ptBlockOrigin.GetAngle(rock.ptBlockOrigin));
                    rock.bolExploded = true;
                    Explode(transaction, database);
                    break;
                }
            }
            return points;
        }

        private static bool UFOHitsRock(EngineRock rock, clsGetIntersection intersection, clsGetBoundingBox bounding, bool checkMovement)
        {
            if (bounding.BoundingBoxesOverlap(ufo.lstBoundingBox, rock.lstBoundingBox) &&
                intersection.PolygonsOverlap(ufo.lstMatrix3d, rock.lstMatrix3d))
                return true;
            if (!checkMovement)
                return false;

            double radius = 0;
            foreach (Point2d point in rock.lstOriginal)
                radius = Math.Max(radius, Math.Sqrt(point.X * point.X + point.Y * point.Y) * Math.Abs(rock.dblScale));
            double halfWidth = (ufo.lstBoundingBox[2].X - ufo.lstBoundingBox[0].X) / 2;
            double halfHeight = (ufo.lstBoundingBox[2].Y - ufo.lstBoundingBox[0].Y) / 2;
            if (Math.Max(previousOrigin.X, unwrappedOrigin.X) + halfWidth < Math.Min(rock.previousOrigin.X, rock.unwrappedOrigin.X) - radius ||
                Math.Min(previousOrigin.X, unwrappedOrigin.X) - halfWidth > Math.Max(rock.previousOrigin.X, rock.unwrappedOrigin.X) + radius ||
                Math.Max(previousOrigin.Y, unwrappedOrigin.Y) + halfHeight < Math.Min(rock.previousOrigin.Y, rock.unwrappedOrigin.Y) - radius ||
                Math.Min(previousOrigin.Y, unwrappedOrigin.Y) - halfHeight > Math.Max(rock.previousOrigin.Y, rock.unwrappedOrigin.Y) + radius)
                return false;

            clsGetMatrix3d matrix = new clsGetMatrix3d();
            // Approximate rotation in small intervals; never sweep across a wrap teleport.
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(rock.dblRotation) / 5.0));
            List<Point2d> ufoStart = TransformAt(matrix, ufo, previousOrigin, unwrappedOrigin, 0, 0);
            List<Point2d> rockStart = TransformAt(matrix, rock, rock.previousOrigin, rock.unwrappedOrigin, rock.previousRotation, 0);
            for (int step = 1; step <= steps; step++)
            {
                double t = (double)step / steps;
                List<Point2d> ufoEnd = TransformAt(matrix, ufo, previousOrigin, unwrappedOrigin, 0, t);
                List<Point2d> rockEnd = TransformAt(matrix, rock, rock.previousOrigin, rock.unwrappedOrigin,
                                                    rock.previousRotation + rock.dblRotation * t, t);
                if (intersection.SweptPolygonsOverlap(ufoStart, ufoEnd, rockStart, rockEnd))
                    return true;
                ufoStart = ufoEnd;
                rockStart = rockEnd;
            }
            return false;
        }

        private static List<Point2d> TransformAt(clsGetMatrix3d matrix, EngineRock entity, Point2d start,
                                                  Point2d end, double rotation, double t)
        {
            Point3d position = new Point3d(start.X + (end.X - start.X) * t,
                                           start.Y + (end.Y - start.Y) * t, 0);
            return matrix.SetPointMatrix(entity.lstOriginal, matrix.CreateTransformMatrix(position, rotation, entity.dblScale));
        }

        private static bool HitsPolygon(EngineBullet bullet, List<Point2d> polygon, bool wrap)
        {
            clsGetInsideBoundary inside = new clsGetInsideBoundary();
            clsGetIntersection intersection = new clsGetIntersection();
            double width = Border[2].X - Border[0].X;
            double height = Border[2].Y - Border[0].Y;
            int limit = wrap ? 1 : 0;
            for (int x = -limit; x <= limit; x++)
            {
                for (int y = -limit; y <= limit; y++)
                {
                    double dx = x * width;
                    double dy = y * height;
                    Point2d start = new Point2d(bullet.previousPosition.X - dx, bullet.previousPosition.Y - dy);
                    Point2d end = new Point2d(bullet.unwrappedPosition.X - dx, bullet.unwrappedPosition.Y - dy);
                    if (inside.IsInside(start, polygon) || inside.IsInside(end, polygon))
                        return true;
                    if (start.Equals(end))
                        continue;
                    Vector startVector = new Vector(start.X, start.Y);
                    Vector endVector = new Vector(end.X, end.Y);
                    for (int i = 0; i < polygon.Count; i++)
                    {
                        Point2d a = polygon[i];
                        Point2d b = polygon[(i + 1) % polygon.Count];
                        if (!a.Equals(b) && intersection.LineSegmentsIntersect(startVector, endVector,
                            new Vector(a.X, a.Y), new Vector(b.X, b.Y), out _, true))
                            return true;
                    }
                }
            }
            return false;
        }

        // Updates the UFO block and clipping cache for the current frame.
        internal static void Draw(Transaction transaction, Database database, clsBlockDisplayCache displayCache)
        {
            clsCacheGetTrim cache = new clsCacheGetTrim(transaction, database, "UFO");
            if (ufo != null && ufo.acBlkRef.IsValid(transaction))
            {
                clsTrim trim = new clsTrim();
                bool visible = trim.IsInsideBorder(ufo.lstBoundingBox);
                if (!visible)
                {
                    double width = StaticRock.dblLineWidth * Math.Abs(ufo.dblScale);
                    trim.DrawOutline(ufo.lstMatrix3d, true, UFOColor, width, cache, displayCache);
                    trim.DrawOutline(new List<Point2d> { ufo.lstMatrix3d[0], ufo.lstMatrix3d[3] }, false, UFOColor, width, cache, displayCache);
                    trim.DrawOutline(new List<Point2d> { ufo.lstMatrix3d[7], ufo.lstMatrix3d[4] }, false, UFOColor, width, cache, displayCache);
                }
                Point3d position = ufo.ptBlockOrigin.ToPoint3d();
                clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Rock(position, 0, visible);
                if (displayCache.NeedsUpdate(ufo.acBlkRef.ObjectId, state))
                {
                    BlockReference block = (BlockReference)transaction.GetObject(ufo.acBlkRef.ObjectId, OpenMode.ForRead);
                    block.UpdateDisplay(position, 0, visible, true);
                    displayCache.Remember(block.ObjectId, state);
                }
            }
            cache.HideRemaining();
        }

        private static void Spawn(Transaction transaction, Database database, BlockTable blocks, bool isSmall)
        {
            small = isSmall;
            horizontalDirection = Random.Next(2) == 0 ? -1 : 1;
            verticalDirection = Random.Next(-1, 2);
            List<Point2d> outline = new clsCreateUFO().GetUFO();
            clsGetBoundingBox boundingBox = new clsGetBoundingBox();
            List<Point2d> shipBounds = boundingBox.GetBoundingBox(StaticRock.engineShip.lstLstOriginalShip[0]);
            List<Point2d> ufoBounds = boundingBox.GetBoundingBox(outline);
            // The ship hull points are rotated to face right, so its nose-to-tail height is its local X extent.
            double shipHeight = (shipBounds[2].X - shipBounds[0].X) * Math.Abs(StaticRock.engineShip.dblScale);
            double ufoWidth = ufoBounds[2].X - ufoBounds[0].X;
            double scale = shipHeight * (small ? 0.75 : 1.5) / ufoWidth;
            double halfWidth = ufoWidth * scale / 2;
            Point2d position = new Point2d(horizontalDirection > 0 ? Border[0].X - halfWidth : Border[2].X + halfWidth,
                                           Border[0].Y + Random.NextDouble() * (Border[2].Y - Border[0].Y));
            clsCacheGetRock pool = new clsCacheGetRock();
            BlockReference block = pool.TakeBlock(transaction, database, blocks, BlockName);
            if (block == null)
            {
                clsAddBlock builder = new clsAddBlock();
                if (blocks.Has(BlockName))
                    block = builder.InsertBlock(BlockName, "0", UFOColor, transaction, database);
                else
                {
                    clsAddGeometry geometry = new clsAddGeometry();
                    Polyline polyline = geometry.AddPolyLine(transaction, database, outline, 0, StaticRock.dblLineWidth);
                    Polyline middle = geometry.AddPolyLine(transaction, database,
                        new List<Point2d> { outline[0], outline[3] }, 0, StaticRock.dblLineWidth, false);
                    Polyline top = geometry.AddPolyLine(transaction, database,
                        new List<Point2d> { outline[7], outline[4] }, 0, StaticRock.dblLineWidth, false);
                    block = builder.CreateBlock(transaction, database, new List<Entity> { polyline, middle, top }, BlockName, blocks);
                }
            }
            if (block == null)
                throw new InvalidOperationException("Unable to create the UFO block.");
            block.Position = position.ToPoint3d();
            block.Rotation = 0;
            block.ColorIndex = UFOColor;
            block.ScaleFactors = new Scale3d(scale);
            block.Visible = true;
            ufo = new EngineRock(block, BlockName, position, 0, scale, 0, 0, 0, outline, enumSize.Small, UFOColor);
            new clsUpdateMatrix().UpdateMatrix(ref ufo);
            spawnTime = 0;
            fireTime = 0;
            directionTime = 0;
        }

        private static void ExplodeShip(EngineShip ship)
        {
            ship.bolExplode = true;
            if (OperatingSystem.IsWindows())
                clsExplosionSound.PlayRockExplosion(enumSize.Medium);
        }

        private static void Explode(Transaction transaction, Database database, bool playSound = true)
        {
            enumSize size = small ? enumSize.Small : enumSize.Medium;
            double gameScale = Math.Abs(StaticRock.engineShip.dblScale) / 24.0;
            double explosionScale = new clsCreateLevel().GetEnumSize(size) * gameScale;
            new clsCreateExplode().AddExplode(ufo.ptBlockOrigin, explosionScale, UFOColor);
            if (playSound && OperatingSystem.IsWindows())
                clsExplosionSound.PlayRockExplosion(enumSize.Small);
            Release(transaction, database);
        }

        private static void Release(Transaction transaction, Database database)
        {
            if (ufo != null)
            {
                if (ufo.acBlkRef.ObjectId.Database == database)
                    new clsCacheGetRock().ReleaseRock(transaction, database, ufo.acBlkRef);
                ufo = null;
            }
            leavingScreen = false;
            spawnTime = 0;
        }

        // Completes frame cleanup for a UFO that is leaving the screen.
        internal static void FinishFrame(Transaction transaction, Database database)
        {
            if (leavingScreen)
                Release(transaction, database);
        }
    }
}
