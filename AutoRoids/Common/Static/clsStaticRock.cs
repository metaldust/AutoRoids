using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.CustomClass.Engine;
using AutoRoids.UserFormCode;
using System;
using System.Collections.Generic;

namespace AutoRoids.Common.Static
{
    internal enum RockOverlapMode { None, Trim, Merge }

    internal static class StaticRock
    {
        internal static string strDrawing;
        internal static Database acDrawing;
        internal static Document acDocument;

        // Maximum visible life icons; additional lives are shown as a count.
        internal const int intMaxDisplayedShips = 10;

        // Star field
        public const double dblOuterWidth = 3150;

        public const double dblOuterHeight = 1950;

        // Default Rock
        public const double dblInnerWidth = 1200;

        public const double dblInnerHeight = 2200;

        // Block Line Width
        internal const double dblLineWidth = 0.03;
        internal const double dblShipLineWidth = 0.003;
        internal const double dblBorderLineWidth = 0.003;
        internal const double dblBorderScale = 100.0;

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
        private static double dblShipMaxSpeed;
        internal static double ShipMaxSpeed => dblShipMaxSpeed;

        internal static double dblGameScale;
        //internal static int intIdleDelay;

        //internal static Boolean bolShowBlocks;
        //internal static Boolean bolShowOverlay;
        internal static Boolean bolBoundingBox;

        internal static Boolean bolZoomToShip;
        internal static RockOverlapMode rockOverlapMode;
        internal static bool bolHideStarsBehindRocks;
        internal static bool bolTransientGraphics;

        // Engine Objects
        internal static List<EngineRock> lstEngineRock;

        internal static List<EngineBullet> lstBullets;
        internal static List<EngineExplode> lstExplode;

        // Temp Lines
        internal static List<EngineBoundingBox> lstBoundingBox;

        internal static List<EngineShipDebris> lstShipDebris;

        internal static EngineShip engineShip;
        internal static EngineBackGround engineBackGround;
        internal static EngineScore engineScore;

        internal static List<Polyline> lstPline = new List<Polyline>();
        internal static List<DBPoint> lstPoint = new List<DBPoint>();

        // Loads rock configuration values from the application registry.
        internal static void SetStaticRegistry()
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
            StaticRock.bolZoomToShip = clsReg.GetZoomToShip();
            StaticRock.rockOverlapMode = clsReg.GetRockOverlapMode();
            StaticRock.bolHideStarsBehindRocks = clsReg.GetHideStarsBehindRocks();
            StaticRock.dblBulletOffset = dblShipMaxSpeed * 2;
        }
    }
}