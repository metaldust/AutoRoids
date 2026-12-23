using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.UserFormCode;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    internal class clsCreateExplode
    {
        // Creates eight evenly distributed explosion particles around a point.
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

        // Creates the rotating death-blossom bullet pattern at the supplied origin.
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

        // Creates and relocates fragment rocks for an exploded rock target.
        internal List<EngineRock> CreateNewExplodedRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                                    enumSize RockSize, Point2d ptOrigin, double dblAngle,
                                                    int intColorIndex)
        {
            clsCreatePoints clsGeneratePoints = new clsCreatePoints();

            int intRockCount = GetRandomNumber(new List<int> { 2, 3 }, new List<double> { 90, 10 });

            clsCreateLevel clsCreateLevel = new clsCreateLevel();
            clsCreateLevel.GetNextSize(ref RockSize);

            List<enumSize> lstRockSize = new List<enumSize> { RockSize };

            clsCreateRock clsCreateRock = new clsCreateRock();
            List<EngineRock> lstGameRock = clsCreateRock.CreateGameRock(acTrans, acDb, acBlkTbl, intRockCount, lstRockSize);

            // Override the default locations and set them to match the center of the existing target
            clsReg clsReg = new clsReg();

            clsReg.GetRockMinDistance(out double dblMin);
            clsReg.GetRockMaxDistance(out double dblMax);

            List<double> lstNext = GetNextAngle(intRockCount, dblAngle);

            double dblAddVelocity = 2;

            Random random = clsGeneratePoints.GetRandom();

            for (int i = 0; i < lstGameRock.Count; i++)
            {
                double dblRandomAngle = random.GetDouble(0, 45);

                lstGameRock[i].acBlkRef.Position = ptOrigin.ToPoint3d();
                lstGameRock[i].acBlkRef.ColorIndex = intColorIndex;

                lstGameRock[i].dblAngle = lstNext[i];

                lstGameRock[i].dblDistance =
                    random.GetDouble(dblMin + dblAddVelocity,
                                     dblMax + dblAddVelocity);

                lstGameRock[i].dblRotation *= 2;
                lstGameRock[i].ptBlockOrigin = ptOrigin;
                lstGameRock[i].intColorIndex = intColorIndex;
                EngineRock rock = lstGameRock[i];
                new clsUpdateMatrix().UpdateMatrix(ref rock);
            }

            return lstGameRock;
        }

        // Selects a random list index using the supplied probability weights.
        internal int GetRandomNumber(List<int> lstNumbers, List<double> lstProbability)
        {
            ArgumentNullException.ThrowIfNull(lstNumbers);
            ArgumentNullException.ThrowIfNull(lstProbability);

            if (lstNumbers.Count != lstProbability.Count)
                throw new ArgumentException("The count of numbers and probabilities must be the same.");

            double totalProbability = 0;
            int lastPositiveIndex = -1;
            for (int i = 0; i < lstProbability.Count; i++)
            {
                double probability = lstProbability[i];
                if (!double.IsFinite(probability) || probability < 0)
                    throw new ArgumentException("Probabilities must be finite and non-negative.", nameof(lstProbability));
                if (probability > 0)
                    lastPositiveIndex = i;
                totalProbability += probability;
            }
            if (!double.IsFinite(totalProbability) || totalProbability <= 0)
                throw new ArgumentException("Total probability must be finite and greater than zero.", nameof(lstProbability));

            double randomValue = clsCreatePoints._random.NextDouble() * totalProbability;
            double cumulativeProbability = 0;
            for (int i = 0; i < lstNumbers.Count; i++)
            {
                cumulativeProbability += lstProbability[i];
                if (randomValue < cumulativeProbability)
                    return lstNumbers[i];
            }

            // Rounding can put the draw at the total; a zero-weight entry must not be selected.
            return lstNumbers[lastPositiveIndex];
        }

        // Clears the active explosion particle collection if it exists.
        internal void EraseGameExplode()
        {
            StaticRock.lstExplode?.Clear();
        }

        // Calculates evenly spaced fragment angles from the supplied starting angle.
        internal List<double> GetNextAngle(int intCount, double dblAngle)
        {
            if (intCount == 2 || intCount == 4)
                dblAngle += 180.0 / intCount;

            List<double> lstAngle = new List<double>();
            double dblIncrement = 360.0 / intCount;
            for (int i = 0; i < intCount; i++)
                lstAngle.Add((dblAngle + (i * dblIncrement)).NormalizeAngle());
            return lstAngle;
        }
    }
}