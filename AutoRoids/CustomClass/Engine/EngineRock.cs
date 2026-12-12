using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using System;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineRock
    {
        internal BlockReference acBlkRef;
        internal string strBlockName;

        // Constant Values
        internal double dblScale;

        internal double dblDistance;

        internal int intColorIndex;
        internal enumSize enumSize;
        internal enumType enumType;

        internal List<Point2d> lstCollision;

        // Dynamic Values
        internal Point2d ptBlockOrigin;

        internal double dblCurrentRotation;

        internal double dblNextRotation;
        internal double dblVector;

        internal List<Point2d> lstMatrix3d;
        internal List<Point2d> lstBoundingBox;

        internal Boolean bolExploded;
        internal bool bolSuspendGravityUntilWrap;
        internal double dblGravityBlend;
        internal ObjectId objSolidGravityLock = ObjectId.Null;

        internal Polyline acPline;
        internal readonly Bounce.clsGenerateBall.RockSquash Physics = new Bounce.clsGenerateBall.RockSquash();
        internal ObjectId objPhysicsOutline = ObjectId.Null;
        internal bool? bolPhysicsBlockVisible;

        internal EngineRock(BlockReference acBlkRef, String strBlockName, Point2d ptBlockOrigin,
                            double dblCurrentRotation, double dblScale,
                            double dblVector, double dblRotation, double dblDistance,
                            List<Point2d> lstCollision, enumSize enumSize, enumType enumType, 
                            int intColorIndex, Polyline acPline)
        {
            this.acBlkRef = acBlkRef;
            this.strBlockName = strBlockName;
            this.ptBlockOrigin = ptBlockOrigin;
            this.dblScale = dblScale;
            this.acPline = acPline;
            this.dblCurrentRotation = dblCurrentRotation;
            this.dblVector = dblVector;
            this.dblNextRotation = dblRotation;
            this.dblDistance = dblDistance;
            this.lstCollision = lstCollision;
            this.enumSize = enumSize;
            this.enumType = enumType;
            this.intColorIndex = intColorIndex;
        }
    }
}