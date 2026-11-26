using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.UserFormCode;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    internal class clsCreateExplode
    {
        internal void AddExplode(Point2d ptOrigin, double dblScale, int intColor)
        {
            if (StaticRock.lstExplode == null)
                StaticRock.lstExplode = new List<EngineExplode>();

            List<Double> lstDirection = new List<double>();

            int intCount = 8;
            double dblAngle = 360.0 / intCount;
            for (int i = 0; i < intCount; i++)
                lstDirection.Add(i * dblAngle);

            for (int i = 0; i < lstDirection.Count; i++)
            {
                EngineExplode engineExplode = new EngineExplode(ptOrigin, lstDirection[i], dblScale, intColor);

                StaticRock.lstExplode.Add(engineExplode);
            }
        }

        internal static double dblRotateAngle = 0;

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
                intCount = 6;
                intColorIndex = 1;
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

        internal void EraseGameExplode()
        {
            if (StaticRock.lstExplode != null)
                StaticRock.lstExplode.Clear();
        }
    }
}