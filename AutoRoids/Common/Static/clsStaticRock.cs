using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.CustomClass.Engine; 
using System;
using System.Collections.Generic;
using AutoRoids.Common.Storage;

namespace AutoRoids.Common.Static
{
    internal static class StaticRock
    {
        internal static string strDrawing;

        // Number of Ships
        internal const int intPlayerNumber = 5;

        // Star field
        public const double dblOuterWidth = 3150;

        public const double dblOuterHeight = 1950;

        // Default Rock
        public const double dblInnerWidth = 1200;

        public const double dblInnerHeight = 2200;

        // Block Line Width
        internal const double dblLineWidth = 0.03;

        // Bullet Times
        internal static double dblBulletOffset = 30;

        internal const double dblBulletMaxTravel = 2000;

        internal static int intBulletDelay = 150;

        internal static int intDeathBlossomDelay = 50;

        // Explode Rock Speed
        internal static readonly double dblExplodeSpeed = 1.0;

        // Registry

        internal static double dblRockAngle;

        internal static double dblRockMinDistance;
        internal static double dblRockMaxDistance;

        internal static double dblRockMinRotation;
        internal static double dblRockMaxRotation;

        internal static double dblShipAngle;
        internal static double dblShipMaxSpeed;

        internal static double dblGameScale;

        internal static Boolean bolBoundingBox;
        internal static Boolean bolCellDebugBox;
        internal static Boolean bolDebugCellCompareLines;

        internal static Boolean bolZoomToShip;
        internal static Boolean bolExplodeRepelRocks;
        internal static Boolean bolGravityAssist;
        internal static Boolean bolShipGravity;
        internal static Boolean bolGravityLines;
        internal static Boolean bolRockCollisionTransferSpeed;
        internal static Boolean bolRockSolidBounce;
        internal static Boolean bolMineCollision;
        internal static Boolean bolMineExplodeBase;
        internal static Boolean bolShipCollision;
        internal static Boolean bolShipBounce;
        internal static Boolean bolShipRedirect;
        internal static Boolean bolBulletBounce;
        internal static Boolean bolRockBorderBounce;
        internal static Boolean bolSolidGravity;
        internal static string strGravityProfile = "Balanced";
        internal static string strGameMode = "All";
        internal static double dblGravityReach = 1450;
        internal static double dblMineGravityReach = 1450;
        internal static double dblSolidGravityReach = 1450;
        internal static double dblGravityTurnStrength = 10;
        internal static double dblGravityMaxInfluence = 1.0;
        internal static double dblGravityInwardPull = 1.0;
        internal static double dblMineGravityInwardPull = 1.0;
        internal static double dblExplodeRepelStrength = 1.0;

        // Mine flow-field navigation
        internal static bool bolMineFlowFieldNavigation = true;
        internal static bool bolMineNavigationDebug = true;
        internal static bool bolMineSeparation = true;

        internal static double dblNavWorldWidth = 3600.0;
        internal static double dblNavWorldHeight = 2400.0;
        internal static double dblNavCellSize = 100.0;
        internal static double dblNavObstacleClearance = 50.0;
        internal static double dblMineFlowUpdateIntervalSec = 1.0;
        internal static double dblMineFlowTargetMoveThreshold = 100.0;

        internal static double dblMineNavigationSpeed = 5.0;
        internal static double dblMineMaxTurnRateDegPerSec = 240.0;
        internal static double dblMineSteeringResponsiveness = 6.0;
        internal static double dblMineAcceleration = 20.0;
        internal static double dblMineDeceleration = 24.0;

        internal static double dblMineAvoidanceProbeDistance = 70.0;
        internal static double dblMineAvoidanceHysteresisSec = 0.35;
        internal static double dblMineObstacleAvoidanceStrength = 0.25;
        internal static double dblMineSeparationDistance = 10.0;
        internal static double dblMineSeparationStrength = 1.1;

        // Mine debug density controls (set intMineDebugBlockedStride = 0 to hide red blocked-cell boxes)
        internal static int intMineDebugArrowStride = 1;
        internal static int intMineDebugBlockedStride = 0;
        internal static int intMineDebugMaxOverlayElements = 1800;
        internal static double dblMineDebugRadius = 5000.0;

        // Engine Objects
        internal static List<EngineRock> lstEngineRock;

        internal static List<EngineBullet> lstBullets;
        internal static List<EngineExplode> lstExplode;

        // Temp Lines
        internal static List<EngineBoundingBox> lstBoundingBox;

        internal static List<EngineShipDebris> lstShipDebris;

        // Gravity Vectors
        internal static List<EngineVector> lstVector;

        internal static EngineShip engineShip;
        internal static EngineBackGround engineBackGround;
        internal static EngineScore engineScore;

        internal static List<Polyline> lstLines = new List<Polyline>();
        internal static List<DBPoint> lstPoint = new List<DBPoint>();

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
            StaticRock.bolMineSeparation = clsReg.GetMineSeparation();
            StaticRock.strGravityProfile = clsReg.GetGravityProfile();
            StaticRock.strGameMode = clsReg.GetGameMode();
            clsReg.GetGravityReach(out dblGravityReach);
            clsReg.GetMineGravityReach(out dblMineGravityReach);
            clsReg.GetSolidGravityReach(out dblSolidGravityReach);
            clsReg.GetGravityTurnStrength(out dblGravityTurnStrength);
            clsReg.GetGravityMaxInfluence(out dblGravityMaxInfluence);
            clsReg.GetGravityInwardPull(out dblGravityInwardPull);
            clsReg.GetMineGravityInwardPull(out dblMineGravityInwardPull);
            clsReg.GetExplodeRepelStrength(out dblExplodeRepelStrength);
            StaticRock.dblBulletOffset = dblShipMaxSpeed * 2;
        }
    }
}