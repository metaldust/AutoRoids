using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    public class clsCreateLevel
    {
        internal void GetDataRock(ref int intRockCount,
                                  ref List<enumSize> lstEnumSize,
                                  ref List<enumType> lstEnumType,
                                  ref List<Point2d> lstOrigin,
                                  ref List<Double> lstBlockRotation,
                                  ref List<int> lstColorIndex,
                                  ref List<int> lstTypeIndex,
                                  out List<Double> lstTravelAngle,
                                  out List<Double> lstTravelRotation,
                                  out List<Double> lstTravelDistance,
                                  out List<double> lstScale)
        {
            // Get Maximum Rock Speed

            double dblRockMinDistance = StaticRock.dblRockMinDistance;
            double dblRockMaxDistance = StaticRock.dblRockMaxDistance;

            double dblRockMinRotation = StaticRock.dblRockMinRotation;
            double dblRockMaxRotation = StaticRock.dblRockMaxRotation;

            double dblRockAngle = StaticRock.dblRockAngle;

            // -----------------------------------------------------

            int intCurrentRockCount = intRockCount;
            List<Double> _lstScale = new List<double>();
            // List<double> _lstPosNeg = new List<double>();

            for (int i = 0; i < lstEnumSize.Count; i++)
            {
                _lstScale.Add(GetEnumSize(lstEnumSize[i]));
                // _lstPosNeg.Add(i.IsEven() ? 1.0 : -1.0);
            }

            lstTravelAngle = new List<double>();
            lstTravelRotation = new List<double>();
            lstTravelDistance = new List<double>();
            lstScale = new List<double>();

            clsCreatePoints clsGeneratePoints = new clsCreatePoints();
            Random random = clsGeneratePoints.GetRandom();

            List<enumSize> lstNewEnumSize = new List<enumSize>();
            List<enumType> lstNewEnumType = new List<enumType>();

            // Add Offset to each item
            for (int i = 0; i < intRockCount; i++)
            {
                int intRandom = random.Next(0, _lstScale.Count);
                lstScale.Add(_lstScale[intRandom] * StaticRock.dblGameScale);

                lstNewEnumSize.Add(lstEnumSize[intRandom]);
                lstNewEnumType.Add(lstEnumType[intRandom]);

                double dblVector = dblRockAngle;
                // Spinning of Rock
                double dblRotation = GetRandom(random, dblRockMinRotation, dblRockMaxRotation, 0.1);

                // Distance Traveled per Idle
                double dblDistance = GetRandom(random, dblRockMinDistance, dblRockMaxDistance, 0.1);

                double dblPosNeg = i.IsEven() ? 1.0 : -1.0;

                dblVector = (dblVector * dblPosNeg).NormalizeAngle();

                lstTravelAngle.Add(dblVector);
                lstTravelDistance.Add(dblDistance);
                lstTravelRotation.Add(dblRotation * dblPosNeg);
            }

            lstTravelDistance = lstTravelDistance.RoundTo(8);
            lstTravelRotation = lstTravelRotation.RoundTo(8);
            lstTravelAngle = lstTravelAngle.RoundTo(8);

            lstEnumSize = lstNewEnumSize;
            lstEnumType = lstNewEnumType;
        }


        internal double GetNextSize(ref enumSize enumSize)
        {
            double dblScale = 0;

            switch (enumSize)
            {
                case enumSize.Large:
                    enumSize = enumSize.Medium;
                    dblScale = 12;
                    break;

                case enumSize.Medium:
                    enumSize = enumSize.Small;
                    dblScale = 6;
                    break;

                default:
                    break;
            }

            return dblScale;
        }

        internal double GetEnumSize(enumSize enumSize)
        {
            double dblScale = 0;

            switch (enumSize)
            {
                case enumSize.Large:
                    dblScale = 24;
                    break;

                case enumSize.Medium:
                    dblScale = 12;
                    break;

                case enumSize.Small:
                    dblScale = 6;
                    break;

                default:
                    break;
            }

            return dblScale;
        }

        internal double Randomize(Random random, double dblValue, double dblRandom)
        {
            dblValue += dblRandom;

            return dblValue;
        }

        internal double RandomizeNegative(Random random, double dblValue)
        {
            if (GetRandomBoolean(random))
                dblValue *= -1;

            return dblValue;
        }

        private static double GetRandom(Random random, double minValue, double maxValue, double increment)
        {
            double randomValue = minValue;

            if (maxValue > minValue)
            {
                // Calculate the number of possible values within the range and increment
                int numberOfPossibleValues = (int)((maxValue - minValue) / increment) + 1;

                // Generate a random index within the range of possible values
                int randomIndex = random.Next(0, numberOfPossibleValues);

                // Calculate the random double value based on the random index and increment
                randomValue = minValue + randomIndex * increment;
            }
            return randomValue;
        }

        private static bool GetRandomBoolean(Random random)
        {
            return random.Next(2) == 0;
        }
    }
}