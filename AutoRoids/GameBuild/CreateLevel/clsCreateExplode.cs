using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine; 
using AutoRoids.Common.Storage;
using System;
using System.Collections.Generic;
using System.Windows.Media.Animation;

namespace AutoRoids.GameBuild.CreateLevel
{
    // Creates explosion particles/death-blossom bullets and spawn fragments after destruction.
    internal class clsCreateExplode
    {
        private const int intDefaultExplodeBurstCount = 8;
        private const int intMaxExplosionsPerEvent = 6;
        private const int intLowerActiveExplosionsLimit = 50;
        private const int intUpperActiveExplosionsLimit = 100;

        // Adds one radial explosion burst centered at ptOrigin.
        internal void AddExplode(Point2d ptOrigin, double dblScale, int intColor)
        {
            AddExplode(ptOrigin, dblScale, intColor, 0.0);
        }

        // Adds explosion rays rotated from a base direction.
        internal void AddExplode(Point2d ptOrigin, double dblScale, int intColor, double dblBaseAngle)
        {
            if (StaticRock.lstExplode == null)
                StaticRock.lstExplode = new List<EngineExplode>();

            int intActiveExplosions = StaticRock.lstExplode.Count;
            int intPerEventLimit = GetPerEventExplosionLimit(intActiveExplosions);

            int intCount = Math.Min(intDefaultExplodeBurstCount, intPerEventLimit);
            if (intCount <= 0)
                return;

            double dblAngle = 360.0 / intCount;
            for (int i = 0; i < intCount; i++)
            {
                double dblDirection = (dblBaseAngle + (i * dblAngle)).NormalizeAngle();
                EngineExplode engineExplode = new EngineExplode(ptOrigin, dblDirection, dblScale, intColor);

                StaticRock.lstExplode.Add(engineExplode);
            }
        }

        // Dynamically limits new explosion count based on current active load.
        private int GetPerEventExplosionLimit(int intActiveExplosions)
        {
            if (intActiveExplosions > intUpperActiveExplosionsLimit)
                return 0;

            if (intActiveExplosions < intLowerActiveExplosionsLimit)
                return intMaxExplosionsPerEvent;

            int intTransitionRange = (intUpperActiveExplosionsLimit - intLowerActiveExplosionsLimit) + 1;
            int intStepWidth = Math.Max(1, (int)Math.Ceiling((double)intTransitionRange / intMaxExplosionsPerEvent));
            int intReduction = (intActiveExplosions - intLowerActiveExplosionsLimit) / intStepWidth;

            return Math.Max(1, intMaxExplosionsPerEvent - intReduction);
        }

        internal static double dblRotateAngle = 0;

        // Emits rotating radial bullet pattern from ship center.
        internal void AddDeathBlossom(Point2d ptOrigin)
        {
            if (StaticRock.lstExplode == null)
                StaticRock.lstExplode = new List<EngineExplode>();

            List<Double> lstDirection = new List<double>();

            int intCount = 6;
            double dblAngle = (360.0 / intCount);

            dblAngle = dblAngle.NormalizeAngle();

            for (int i = 0; i < intCount; i++)
                lstDirection.Add(dblAngle * i + dblRotateAngle);

            for (int i = 0; i < lstDirection.Count; i++)
            {
                EngineBullet engineBullet = new EngineBullet(ptOrigin, lstDirection[i]);
                //engineBullet.intColor = 1;

                StaticRock.lstBullets.Add(engineBullet);
            }

            dblRotateAngle += 5;
            dblRotateAngle = dblRotateAngle.NormalizeAngle();
        }

        // Spawns child rocks/mines from destroyed parent and rewires runtime vectors/speeds.
        internal List<EngineRock>
            CreateNewExplodedRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                  string strBlockName,
                                  enumSize enumSize, enumType enumType,
                                  Point2d ptOrigin,
                                  double dblVector,
                                  int intColorIndex)
        {
            const double dblDistanceScale = 0.1;

            clsCreatePoints clsGeneratePoints = new clsCreatePoints();
            Random random = clsGeneratePoints.GetRandom();

            int intCount = 2;

            if (enumType == enumType.Base &&
                enumSize == enumSize.Medium)
            {
                enumType = enumType.Mine;
                intCount = random.GetInt(6, 10);
                // intColorIndex = random.GetInt(1, 6);
            }
            List<double> lstDirection = new List<double>();

            double dblAngle = 360.0 / intCount;
            for (int i = 0; i < intCount; i++)
                lstDirection.Add((i * dblAngle) + 90);

            clsCreateLevel clsCreateLevel = new clsCreateLevel();
            clsCreateLevel.GetNextSize(ref enumSize);

            List<enumSize> lstEnumSize = new List<enumSize> { enumSize };

            List<enumType> lstEnumType = new List<enumType> { enumType };

            clsCreateRock clsCreateRock = new clsCreateRock();
            List<EngineRock> lstGameRock =
                clsCreateRock.CreateGameRock(acTrans, acDb, acBlkTbl, intCount,
                                             lstEnumSize, lstEnumType);

            // Override the default locations and set them to match the center of the existing target
            clsReg clsReg = new clsReg();

            clsReg.GetRockMinDistance(out double dblMin);
            clsReg.GetRockMaxDistance(out double dblMax);

            if (dblMax < dblMin)
            {
                double dblTemp = dblMin;
                dblMin = dblMax;
                dblMax = dblTemp;
            }

            double dblScaledMin = dblMin * dblDistanceScale;
            double dblScaledMax = dblMax * dblDistanceScale;

            for (int i = 0; i < lstGameRock.Count; i++)
            {        

                double dblRandomAngle = random.GetDouble(0, 0);

                lstGameRock[i].acBlkRef.Position = ptOrigin.ToPoint3d();
                lstGameRock[i].acBlkRef.ColorIndex = intColorIndex;

                double dblNewVector1 = ((dblVector + lstDirection[i]) + dblRandomAngle).NormalizeAngle();
                double dblNewVector2 = ((dblVector + lstDirection[i]) - dblRandomAngle).NormalizeAngle();

                if (i.IsEven())
                    lstGameRock[i].dblVector = dblNewVector1;
                else
                    lstGameRock[i].dblVector = dblNewVector2;

                lstGameRock[i].dblDistance = random.GetDouble(dblMin, dblMax);

                lstGameRock[i].dblNextRotation *= 2;
                lstGameRock[i].ptBlockOrigin = ptOrigin;
                lstGameRock[i].intColorIndex = intColorIndex;
            }

            return lstGameRock;
        }

        // Clears all active explosion particles.
        internal void EraseGameExplode()
        {
            if (StaticRock.lstExplode != null)
                StaticRock.lstExplode.Clear();
        }
    }
}