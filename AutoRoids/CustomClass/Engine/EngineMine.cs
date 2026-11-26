using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using System;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineMine
    {
        internal BlockReference acBlkRef;
        internal string strBlockName;

        // Constant Values
        internal double dblScale;

        internal double dblDistance;

        internal int intColorIndex;
        internal enumSize MineSize;

        // Dynamic Values
        internal Point2d ptBlockOrigin;

        internal double dblCurrentRotation;

        internal double dblRotation;
        internal double dblAngle;

        internal List<Point2d> lstMatrix3d;
        internal List<Point2d> lstBoundingBox;

        internal Boolean bolExploded;
        internal bool bolSuspendGravityUntilWrap;
        internal double dblGravityBlend;

        internal EngineMine(BlockReference acBlkRef, String strBlockName, Point2d ptBlockOrigin,
                            double dblCurrentRotation, double dblScale,
                            double dblVector, double dblNextRotation, double dblDistance,
                            enumSize MineSize, int intColorIndex)
        {
            this.acBlkRef = acBlkRef;
            this.strBlockName = strBlockName;
            this.ptBlockOrigin = ptBlockOrigin;
            this.dblScale = dblScale;

            this.dblCurrentRotation = dblCurrentRotation;
            this.dblAngle = dblVector;
            this.dblRotation = dblNextRotation;
            this.dblDistance = dblDistance;

            this.MineSize = MineSize;
            this.intColorIndex = intColorIndex;
        }
    }
}