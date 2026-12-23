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
    internal class clsCreateUFO
    {
        // Returns the outline points of the UFO shape in local coordinates.
        internal List<Point2d> GetUFO()
        {
            List<Point2d> lstPoints = new List<Point2d>()
            {   new Point2d(-40, -8),
                new Point2d(-16, -24),
                new Point2d(16, -24),
                new Point2d(40, -8),
                new Point2d(16, 8),
                new Point2d(8, 24),
                new Point2d(-8, 24),
                new Point2d(-16, 8),
                new Point2d(-40, -8)
            };

            return lstPoints;
        }
    }
}
