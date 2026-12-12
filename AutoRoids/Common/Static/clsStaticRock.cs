using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.CustomClass.Engine;
using System;
using System.Collections.Generic;
using AutoRoids.Common.Storage;

namespace AutoRoids.Common.Static
{
    internal static class StaticRock
    {
        internal static string strDrawing; // Name/path of the active drawing document used by the game loop.

        // Number of Ships
        internal const int intPlayerNumber = 5; // Number of life icons/ships shown for the player.

        // Star field
        public const double dblOuterWidth = 3150; // Outer background/starfield width.

        public const double dblOuterHeight = 1950; // Outer background/starfield height.

        // Default Rock
        public const double dblInnerWidth = 1200; // Inner play-area reference width.

        public const double dblInnerHeight = 2200; // Inner play-area reference height.

        // Block Line Width
        internal const double dblLineWidth = 0.03; // Default polyline width for generated entities.

        // Bullet Times
        internal static double dblBulletOffset = 30; // Bullet spawn offset from ship nose (computed from ship speed).

        internal const double dblBulletMaxTravel = 2000; // Maximum bullet travel distance before expiry.

        internal static int intBulletDelay = 150; // Bullet fire cooldown (ms-equivalent timing in loop).

        internal static int intDeathBlossomDelay = 50; // Death-blossom fire cadence.

        // Explode Rock Speed
        internal static readonly double dblExplodeSpeed = 1.0; // Explosion fragment offset speed.

        // Registry

        internal static double dblRockAngle; // Base heading angle used by newly spawned rocks.

        internal static double dblRockMinDistance; // Minimum rock linear movement speed.
        internal static double dblRockMaxDistance; // Maximum rock linear movement speed.

        internal static double dblRockMinRotation; // Minimum rock spin speed.
        internal static double dblRockMaxRotation; // Maximum rock spin speed.

        internal static double dblShipAngle; // Ship rotation step per input tick.
        internal static double dblShipMaxSpeed; // Ship thrust/max velocity target.

        internal static double dblGameScale; // Global geometry scaling factor.

        internal static Boolean bolBoundingBox; // Show general bounding-box debug overlays.
        internal static Boolean bolCellDebugBox; // Show collision cell debug boxes.
        internal static Boolean bolDebugCellCompareLines; // Show debug compare lines between cell occupants.

        internal static Boolean bolZoomToShip; // Keep camera centered around ship.
        internal static Boolean bolExplodeRepelRocks; // Enable ship-explosion repulsion on rocks.
        internal static Boolean bolGravityAssist; // Enable additional core-assist in gravity steering.
        internal static Boolean bolShipGravity; // Enable ship as gravity source.
        internal static Boolean bolGravityLines; // Draw gravity source-to-target helper lines.
        internal static Boolean bolRockCollisionTransferSpeed; // Exchange speed between rocks on collision.
        internal static Boolean bolRockSolidBounce; // Enable bounce/collision response for rock-like entities.
        internal static Boolean bolMineCollision; // Enable mine collision/bounce interactions.
        internal static Boolean bolMineExplodeBase; // Enable mine contact to explode base entities.
        internal static Boolean bolShipCollision; // Enable ship collisions with rocks/mines.
        internal static Boolean bolShipBounce; // Enable ship bouncing on borders/obstacles.
        internal static Boolean bolShipRedirect; // Align ship facing to movement after bounce.
        internal static Boolean bolBulletBounce; // Enable bullet bouncing against solid obstacles.
        internal static Boolean bolRockBorderBounce; // Bounce rocks at border instead of wrapping.
        internal static Boolean bolSolidGravity; // Enable solids as gravity source for mines.
        internal static string strGravityProfile = "Balanced"; // Active gravity tuning profile name.
        internal static string strGameMode = "All"; // Active game mode preset.
        internal static double dblGravityReach = 1450; // Max ship-gravity influence distance for rocks.
        internal static double dblMineGravityReach = 1450; // Max ship-gravity influence distance for mines.
        internal static double dblSolidGravityReach = 1450; // Max solid-gravity influence distance for mines.
        internal static double dblGravityTurnStrength = 10; // Base turn-rate multiplier in gravity steering.
        internal static double dblGravityMaxInfluence = 1.0; // Cap for overall gravity blend influence.
        internal static double dblGravityInwardPull = 1.0; // Inward pull factor for non-mine gravity steering.
        internal static double dblMineGravityInwardPull = 1.0; // Inward pull factor for mine gravity steering.
        internal static double dblExplodeRepelStrength = 1.0; // Strength multiplier for explosion repulsion.
        internal static double dblBallSquish = 1.0; // Bouncing ball squishiness: 0 rigid, 1 default, 2 very soft.
        internal static bool bolRockPhysics;
        internal static int intRockSubdivisions = 1;

        // Mine flow-field navigation
        internal static bool bolMineFlowFieldNavigation = true; // Enables shared flow-field movement for mines.
        internal static bool bolMineNavigationDebug = true; // Enables flow-field navigation debug overlay.
        internal static bool bolMineDirectionDebug = true; // Enables per-mine heading direction debug lines.
        internal static bool bolMineSeparation = true; // Enables local mine-to-mine separation steering.

        internal static double dblNavWorldWidth = 3600.0; // World width used to build navigation grid.
        internal static double dblNavWorldHeight = 2400.0; // World height used to build navigation grid.
        internal static double dblNavCellSize = 100.0; // Grid cell size for navigation raster.
        internal static double dblNavObstacleClearance = 50.0; // Clearance expansion around rasterized obstacles.
        internal static double dblMineFlowUpdateIntervalSec = 1.0; // Time-based flow-field rebuild interval (<=0 disables interval trigger).
        internal static double dblMineFlowTargetMoveThreshold = 100.0; // Ship movement threshold that triggers flow rebuild.

        internal static double dblMineNavigationSpeed = 5.0; // Target mine speed when navigation steering is active.
        internal static double dblMineMaxTurnRateDegPerSec = 240.0; // Maximum mine turn rate (deg/sec).
                                                                    // Lag
        internal static double dblMineSteeringResponsiveness = 6.0; // Steering interpolation responsiveness multiplier.
        internal static double dblMineAcceleration = 20.0; // Reserved accel tuning (legacy/no-op with fixed mine speed).
        internal static double dblMineDeceleration = 24.0; // Reserved decel tuning (legacy/no-op with fixed mine speed).

        internal static double dblMineAvoidanceProbeDistance = 70.0; // Forward probe distance for obstacle avoidance checks.
        internal static double dblMineAvoidanceHysteresisSec = 0.35; // Side-lock duration to reduce avoidance oscillation.
        internal static double dblMineObstacleAvoidanceStrength = 0.25; // Blend weight for obstacle avoidance steering.
        internal static double dblMineSeparationDistance = 100.0; // Neighbor radius used for mine separation force.
        internal static double dblMineSeparationStrength = 1.1; // Blend weight for separation steering.

        // Distance-based steering response ramp for mines.
        // Closer than this distance => faster heading updates.
        // Farther than this distance => slower heading updates (intentional lag).
        internal static double dblMineDirectionResponseDistance = 1200.0; // Distance ramp for steering lag (0 => no lag ramp).

        // Mine debug density controls (set intMineDebugBlockedStride = 0 to hide red blocked-cell boxes)
        internal static int intMineDebugArrowStride = 1; // Draw every Nth flow arrow cell in debug.
        internal static int intMineDebugBlockedStride = 1; // Draw every Nth blocked cell box (0 disables red blocked boxes).
        internal static int intMineDebugMaxOverlayElements = 1800; // Max debug overlay primitives cached/rendered.

        // Number of angular samples used to build flow-field local direction vectors.
        // Higher values allow finer direction output at additional CPU cost.
        internal static int intMineFlowDirectionSamples = 8; // Angular samples used when generating per-cell flow direction.

        // Engine Objects
        internal static List<EngineRock> lstEngineRock; // Active runtime list of all rock-like entities.

        internal static List<EngineBullet> lstBullets; // Active bullets.
        internal static List<EngineExplode> lstExplode; // Active explosion particles/effects.

        // Temp Lines
        internal static List<EngineBoundingBox> lstBoundingBox; // Per-frame debug line cache (boxes/overlays).
        internal static List<EngineBoundingBox> lstMineDirectionDebug; // Per-frame mine heading debug descriptors (rendered as arrow blocks).
        internal static List<EngineBoundingBox> lstMineBlockedDebug; // Per-frame blocked-cell debug descriptors (rendered as Blocked blocks).

        internal static List<EngineShipDebris> lstShipDebris; // Active ship debris lines.

        // Gravity Vectors
        internal static List<EngineVector> lstVector; // Optional legacy gravity vector debug primitives.

        internal static EngineShip engineShip; // Current player ship runtime object.
        internal static EngineBackGround engineBackGround; // Current background/border runtime object.
        internal static EngineScore engineScore; // Current score/lives runtime object.

        internal static List<Polyline> lstLines = new List<Polyline>(); // Shared temporary polyline references.
        internal static List<DBPoint> lstPoint = new List<DBPoint>(); // Shared temporary point references.

        // Reloads runtime tuning values from registry-backed settings.
        internal static void SetStaticRegistry(Boolean bolInit)
        {
            clsReg clsReg = new clsReg();

            clsReg.GetRockAngle(out dblRockAngle);

            clsReg.GetRockMaxDistance(out dblRockMaxDistance);
            clsReg.GetRockMinDistance(out dblRockMinDistance);

            clsReg.GetRockMaxRotation(out dblRockMaxRotation);
            clsReg.GetRockMinRotation(out dblRockMinRotation);

            clsReg.GetShipRotation(out dblShipAngle);
            clsReg.GetShipThrust(out dblShipMaxSpeed);

            clsReg.GetGameScale(out dblGameScale);

            //clsReg.GetIdleDelay(out StaticRock.intIdleDelay);
            clsReg.GetDeathBlossomDelay(out intDeathBlossomDelay);

            clsReg.GetBulletDelay(out intBulletDelay);

            StaticRock.bolBoundingBox = clsReg.GetShowBoundingBox();
            StaticRock.bolCellDebugBox = clsReg.GetShowCellDebugBox();
            StaticRock.bolDebugCellCompareLines = clsReg.GetShowDebugCellCompareLines();
            StaticRock.bolZoomToShip = clsReg.GetZoomToShip();
            StaticRock.bolExplodeRepelRocks = clsReg.GetExplodeRepelRocks();
            StaticRock.bolGravityAssist = clsReg.GetGravityAssist();
            StaticRock.bolShipGravity = clsReg.GetShipGravity();
            StaticRock.bolGravityLines = clsReg.GetShowGravityLines();
            StaticRock.bolRockCollisionTransferSpeed = clsReg.GetRockCollisionTransferSpeed();
            StaticRock.bolRockSolidBounce = clsReg.GetRockSolidBounce();
            StaticRock.bolMineCollision = clsReg.GetMineCollision();
            StaticRock.bolMineExplodeBase = clsReg.GetMineExplodeBase();
            StaticRock.bolShipCollision = clsReg.GetShipCollision();
            StaticRock.bolShipBounce = clsReg.GetShipBounce();
            StaticRock.bolShipRedirect = clsReg.GetShipRedirect();
            StaticRock.bolBulletBounce = clsReg.GetBulletBounce();
            StaticRock.bolRockBorderBounce = clsReg.GetRockBorderBounce();
            StaticRock.bolSolidGravity = clsReg.GetSolidGravity();
            StaticRock.bolMineFlowFieldNavigation = clsReg.GetMineFlowFieldNavigation();
            StaticRock.bolMineNavigationDebug = clsReg.GetMineNavigationDebug();
            StaticRock.bolMineDirectionDebug = clsReg.GetMineDirectionDebug();
            StaticRock.bolMineSeparation = clsReg.GetMineSeparation();
            StaticRock.intMineFlowDirectionSamples = clsReg.GetMineFlowDirectionSamples();
            StaticRock.strGravityProfile = clsReg.GetGravityProfile();
            StaticRock.strGameMode = clsReg.GetGameMode();
            clsReg.GetGravityReach(out dblGravityReach);
            clsReg.GetMineGravityReach(out dblMineGravityReach);
            clsReg.GetSolidGravityReach(out dblSolidGravityReach);
            clsReg.GetGravityTurnStrength(out dblGravityTurnStrength);
            clsReg.GetGravityMaxInfluence(out dblGravityMaxInfluence);
            clsReg.GetGravityInwardPull(out dblGravityInwardPull);
            clsReg.GetMineGravityInwardPull(out dblMineGravityInwardPull);
            clsReg.GetMineDirectionResponseDistance(out dblMineDirectionResponseDistance);
            clsReg.GetExplodeRepelStrength(out dblExplodeRepelStrength);
            clsReg.GetBallSquish(out dblBallSquish);
            bolRockPhysics = clsReg.GetRockPhysics();
            clsReg.GetRockSubdivisions(out intRockSubdivisions);
            StaticRock.dblBulletOffset = dblShipMaxSpeed * 2;
        }
    }
}