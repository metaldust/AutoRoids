using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.Engine.EngineUpdate;
using AutoRoids.GameBuild.GetPoints;
using AutoRoids.GameBuild.UFO;
using AutoRoids.GameLoop.Movement;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace AutoRoids.AI
{
    internal static class AsteroidsAIController
    {
        internal static readonly AiConfiguration Configuration = new AiConfiguration();
        private static readonly AsteroidsAI Player = new AsteroidsAI(Configuration);
        private static readonly AiFrame Frame = new AiFrame();
        private static readonly List<enumDirection> lstDirections = new List<enumDirection>(5);
        private static readonly List<Point2d> Border = new clsGetPointsBorder().GetBorder(1, true);
        private static readonly StringBuilder DebugText = new StringBuilder();

        private static bool debugEnabled;
        private static bool overlayEnabled, desiredDirectionEnabled, targetTrackingEnabled, bulletIntersectionsEnabled;
        private static bool bulletFiringLineEnabled, targetInterceptMotionEnabled;
        private static bool threatIntersectionsEnabled, dangerZonesEnabled, motionTrailsEnabled, centerRingsEnabled;
        private static bool escapeAlternativesEnabled, velocityArrowsEnabled, targetRankingsEnabled, emergencyStatusEnabled;
        private static void UpdateDiagnostics()
        {
            Player.DebugEnabled = debugEnabled || overlayEnabled;
            Configuration.EnableEscapeAlternatives = overlayEnabled && escapeAlternativesEnabled;
            Configuration.EnableTargetRankings = overlayEnabled && targetRankingsEnabled;
        }
        internal static bool Enabled { get; set; }
        internal static bool OverlayEnabled
        {
            get => overlayEnabled;
            set { overlayEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool DesiredDirectionEnabled
        {
            get => desiredDirectionEnabled;
            set { desiredDirectionEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool TargetTrackingEnabled
        {
            get => targetTrackingEnabled;
            set { targetTrackingEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool BulletIntersectionsEnabled
        {
            get => bulletIntersectionsEnabled;
            set { bulletIntersectionsEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool BulletFiringLineEnabled
        {
            get => bulletFiringLineEnabled;
            set { bulletFiringLineEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool TargetInterceptMotionEnabled
        {
            get => targetInterceptMotionEnabled;
            set { targetInterceptMotionEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool ThreatIntersectionsEnabled
        {
            get => threatIntersectionsEnabled;
            set { threatIntersectionsEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool DangerZonesEnabled
        {
            get => dangerZonesEnabled;
            set { dangerZonesEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool MotionTrailsEnabled
        {
            get => motionTrailsEnabled;
            set { motionTrailsEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool CenterRingsEnabled
        {
            get => centerRingsEnabled;
            set { centerRingsEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool EscapeAlternativesEnabled
        {
            get => escapeAlternativesEnabled;
            set { escapeAlternativesEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool VelocityArrowsEnabled
        {
            get => velocityArrowsEnabled;
            set { velocityArrowsEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool TargetRankingsEnabled
        {
            get => targetRankingsEnabled;
            set { targetRankingsEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool EmergencyStatusEnabled
        {
            get => emergencyStatusEnabled;
            set { emergencyStatusEnabled = value; UpdateDiagnostics(); }
        }
        internal static bool DebugEnabled
        {
            get => debugEnabled;
            set { debugEnabled = value; UpdateDiagnostics(); }
        }

        internal static void DrawOverlay()
        {
            bool gameDrawingActive = StaticRock.acDocument != null &&
                ReferenceEquals(Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument, StaticRock.acDocument);
            if (Enabled && OverlayEnabled && gameDrawingActive && StaticRock.engineShip != null && !StaticRock.engineShip.bolExplode)
            {
                Frame.HyperspaceAvailable = clsMoveHyperSpace.IsReady;
                Frame.HyperspaceCooldownMilliseconds = clsMoveHyperSpace.RemainingCooldownMilliseconds;
                Player.Diagnostics.ShieldActive = StaticRock.engineShip.bolVisibleShield;
                AsteroidsAIOverlay.Draw(Player.Diagnostics, Frame, Configuration, desiredDirectionEnabled,
                    targetTrackingEnabled, bulletIntersectionsEnabled, bulletFiringLineEnabled, targetInterceptMotionEnabled,
                    threatIntersectionsEnabled, dangerZonesEnabled, motionTrailsEnabled, centerRingsEnabled,
                    escapeAlternativesEnabled, velocityArrowsEnabled, targetRankingsEnabled, emergencyStatusEnabled);
            }
            else
                AsteroidsAIOverlay.Clear();
        }

        internal static void Reset()
        {
            Player.Reset();
            Frame.Bodies.Clear();
            Frame.PlayerShots.Clear();
        }

        internal static void Pause()
        {
            Player.Pause();
        }

        internal static void AfterHyperspace()
        {
            Player.AfterHyperspace();
            Frame.Bodies.Clear();
            Frame.PlayerShots.Clear();
        }

        internal static bool CanFireAt(Point2d muzzle, double heading)
        {
            return !Enabled || !Configuration.ConserveAmmo || Player.CanFireAt(Frame, ToVector(muzzle), (float)heading);
        }

        internal static List<enumDirection> GetDirection()
        {
            EngineShip ship = StaticRock.engineShip;
            Frame.Min = ToVector(Border[0]);
            Frame.Max = ToVector(Border[2]);
            Frame.ShipPosition = ToVector(ship.ptBlockOrigin);
            Frame.ShipHeadingDegrees = (float)ship.dblBlockRotation;
            Frame.ShipRadius = Radius(ship.lstLstOriginalShip[0], ship.dblScale);
            Frame.RotationDegreesPerFrame = (float)Math.Abs(StaticRock.dblShipAngle);

            double thrust = Math.Max(0, StaticRock.ShipMaxSpeed);
            double speed = Math.Min(thrust, Math.Max(0, clsMoveShip.dblVelocity * thrust));
            Frame.ShipVelocity = new Vector2((float)(Math.Sin(clsMoveShip.dblLocalAngle) * speed),
                                             (float)(-Math.Cos(clsMoveShip.dblLocalAngle) * speed));
            Frame.Acceleration = (float)(0.015 * thrust);
            Frame.MaxSpeed = (float)(thrust * Math.Min(1, thrust));
            Frame.BulletSpeed = (float)Math.Max(0, StaticRock.dblBulletOffset);
            Frame.BulletLifetime = Frame.BulletSpeed > 0 ? (float)(StaticRock.dblBulletMaxTravel / Frame.BulletSpeed) : 0;
            Frame.BulletMuzzleOffset = (float)(44.149 * StaticRock.dblGameScale);
            Frame.HyperspaceAvailable = clsMoveHyperSpace.IsReady;
            Frame.Bodies.Clear();
            Frame.PlayerShots.Clear();

            foreach (EngineRock rock in StaticRock.lstEngineRock)
            {
                if (rock.bolExploded)
                    continue;
                AiTargetKind kind = rock.RockSize == enumSize.Small ? AiTargetKind.SmallAsteroid :
                                    rock.RockSize == enumSize.Medium ? AiTargetKind.MediumAsteroid : AiTargetKind.LargeAsteroid;
                Frame.Bodies.Add(new AiBody
                {
                    Id = rock,
                    Kind = kind,
                    Position = ToVector(rock.ptBlockOrigin),
                    Velocity = Velocity(rock.dblAngle, rock.dblDistance),
                    Radius = Radius(rock.lstOriginal, rock.dblScale),
                    Score = clsUpdateScore.GetRockPoints(rock.RockSize),
                    RemainingFrames = float.PositiveInfinity
                });
            }

            foreach (EngineRock ufo in clsUpdateUFO.ActiveUFOs)
            {
                Vector2d velocity = clsUpdateUFO.GetVelocity(ufo);
                Frame.Bodies.Add(new AiBody
                {
                    Id = ufo,
                    Kind = clsUpdateUFO.IsSmallUFO(ufo) ? AiTargetKind.SmallUfo : AiTargetKind.LargeUfo,
                    Position = ToVector(ufo.ptBlockOrigin),
                    Velocity = new Vector2((float)velocity.X, (float)velocity.Y),
                    Radius = Radius(ufo.lstOriginal, ufo.dblScale),
                    Score = clsUpdateUFO.GetPoints(ufo),
                    RemainingFrames = float.PositiveInfinity
                });
            }

            if (StaticRock.lstBullets != null)
            {
                foreach (EngineBullet bullet in StaticRock.lstBullets)
                {
                    if (bullet.hasHit || bullet.dblTraveled >= bullet.dblMaxTravel)
                        continue;
                    if (!bullet.isEnemy)
                    {
                        if (Configuration.ConserveAmmo)
                            Frame.PlayerShots.Add(new AiBody
                            {
                                Id = bullet,
                                Position = ToVector(bullet.ptOrigin),
                                Velocity = Velocity(bullet.dblAngle, StaticRock.dblBulletOffset),
                                RemainingFrames = Frame.BulletSpeed > 0
                                    ? (float)Math.Ceiling((bullet.dblMaxTravel - bullet.dblTraveled) / Frame.BulletSpeed) : 0f
                            });
                        continue;
                    }
                    Frame.Bodies.Add(new AiBody
                    {
                        Id = bullet,
                        Kind = AiTargetKind.EnemyBullet,
                        Position = ToVector(bullet.ptOrigin),
                        Velocity = Velocity(bullet.dblAngle, StaticRock.dblBulletOffset),
                        Radius = 0,
                        RemainingFrames = Frame.BulletSpeed > 0
                            ? (float)Math.Ceiling((bullet.dblMaxTravel - bullet.dblTraveled) / Frame.BulletSpeed)
                            : float.PositiveInfinity
                    });
                }
            }

            AiDecision decision = Player.Update(Frame);
            lstDirections.Clear();
            if (decision.Left) lstDirections.Add(enumDirection.Left);
            if (decision.Right) lstDirections.Add(enumDirection.Right);
            if (decision.Thrust) lstDirections.Add(enumDirection.Up);
            if (decision.Fire) lstDirections.Add(enumDirection.Fire);
            if (decision.Hyperspace) lstDirections.Add(enumDirection.Hyperspace);
            if (decision.Shield) lstDirections.Add(enumDirection.Shield);
            return lstDirections;
        }

        internal static string GetDebugText()
        {
            AiDiagnostics diagnostics = Player.Diagnostics;
            DebugText.Clear();
            DebugText.Append("State: ").Append(diagnostics.State)
                .Append("\nShield: ").Append(diagnostics.ShieldActive ? "on" : "off")
                .Append("\nTarget: ").Append(diagnostics.TargetKind.HasValue ? diagnostics.TargetKind.Value.ToString() : "none")
                .Append("  priority: ").Append(diagnostics.TargetPriority.ToString("0.0"));
            if (diagnostics.TargetPosition.HasValue)
            {
                Vector2 target = diagnostics.TargetPosition.Value;
                DebugText.Append(" at (").Append(target.X.ToString("0.0")).Append(", ").Append(target.Y.ToString("0.0")).Append(')');
            }
            DebugText.Append("\nHeading: ").Append(diagnostics.DesiredHeadingDegrees.ToString("0.0"));
            if (diagnostics.InterceptionPoint.HasValue)
            {
                Vector2 point = diagnostics.InterceptionPoint.Value;
                DebugText.Append("\nIntercept: (").Append(point.X.ToString("0.0")).Append(", ").Append(point.Y.ToString("0.0")).Append(')');
            }
            if (diagnostics.EscapeHeadingDegrees.HasValue)
                DebugText.Append("\nEscape: ").Append(diagnostics.EscapeHeadingDegrees.Value.ToString("0.0"));
            foreach (AiThreatDiagnostic threat in diagnostics.Threats)
                DebugText.Append("\nThreat ").Append(threat.Score.ToString("0.0"))
                    .Append(" at (").Append(threat.CollisionPoint.X.ToString("0.0")).Append(", ")
                    .Append(threat.CollisionPoint.Y.ToString("0.0")).Append(") in ")
                    .Append(threat.TimeToClosest.ToString("0.0")).Append(" frames");
            return DebugText.ToString();
        }

        private static Vector2 ToVector(Point2d point) => new Vector2((float)point.X, (float)point.Y);

        private static Vector2 Velocity(double angleDegrees, double distance)
        {
            double angle = angleDegrees * Math.PI / 180;
            return new Vector2((float)(Math.Cos(angle) * distance), (float)(Math.Sin(angle) * distance));
        }

        private static float Radius(List<Point2d> points, double scale)
        {
            double radiusSquared = 0;
            foreach (Point2d point in points)
                radiusSquared = Math.Max(radiusSquared, point.X * point.X + point.Y * point.Y);
            return (float)(Math.Sqrt(radiusSquared) * Math.Abs(scale));
        }
    }
}
