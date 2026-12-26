using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using System;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineRock
    {
        private static long nextDepth;
        internal readonly long depth;
        internal BlockReference acBlkRef;
        internal string strBlockName;

        // Constant Values
        internal double dblScale;

        internal double dblDistance;

        internal int intColorIndex;
        internal enumSize RockSize;
        internal List<Point2d> lstOriginal;

        // Dynamic Values
        internal Point2d ptBlockOrigin;
        internal Point2d previousOrigin;
        internal Point2d unwrappedOrigin;
        internal double previousRotation;

        internal double dblBlockRotation;

        internal double dblRotation;
        internal double dblAngle;

        internal List<Point2d> lstMatrix3d;
        internal List<Point2d> lstBoundingBox;
        internal Point2d geometryOrigin;
        internal double geometryRotation;
        internal double geometryScale;
        internal List<Point2d> geometrySource;

        internal Boolean bolExploded;

        // Initializes a rock with block, transform, geometry, size, and color data.
        internal EngineRock(BlockReference acBlkRef, String strBlockName, Point2d ptBlockOrigin,
                            double dblBlockRotation, double dblScale,
                            double dblAngle, double dblRotation, double dblDistance,
                            List<Point2d> lstOriginal, enumSize rockSize, int intColorIndex)
        {
            depth = System.Threading.Interlocked.Increment(ref nextDepth);
            if (depth <= 0)
                throw new InvalidOperationException("Rock depth values have been exhausted.");
            this.acBlkRef = acBlkRef;
            this.strBlockName = strBlockName;
            this.ptBlockOrigin = ptBlockOrigin;
            this.dblScale = dblScale;
            this.dblBlockRotation = dblBlockRotation;
            this.dblAngle = dblAngle;
            this.dblRotation = dblRotation;
            this.dblDistance = dblDistance;
            this.lstOriginal = lstOriginal;
            this.RockSize = rockSize;
            this.intColorIndex = intColorIndex;
        }
    }
}