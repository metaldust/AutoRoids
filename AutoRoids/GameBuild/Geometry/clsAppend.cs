using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Static;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Geometry
{
    internal class clsAppend
    {
        // Adds a polyline entity to the shared game-line collection.
        internal void AppendToEntity(Polyline acEntity)
        {
            if (StaticRock.lstPline == null)
                StaticRock.lstPline = new List<Polyline>();

            StaticRock.lstPline.Add(acEntity);
        }

        // Adds a database-point entity to the shared game-point collection.
        internal void AppendToEntity(DBPoint acEntity)
        {
            if (StaticRock.lstPoint == null)
                StaticRock.lstPoint = new List<DBPoint>();

            StaticRock.lstPoint.Add(acEntity);
        }
    }
}