using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    /// <summary>
    /// Produces randomized spawn-time movement and scale metadata for rock-like level entities.
    /// </summary>
    public class clsCreateLevel
    {
        // Expands template size/type lists into per-instance runtime values:
        // travel angle, spin rate, speed, and scale.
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

                Geometry.clsRandom clsRandom = new Geometry.clsRandom();

                // Spinning of Rock
                double dblRotation = clsRandom.GetRandom(random, dblRockMinRotation, dblRockMaxRotation, 0.1);

                // Distance Traveled per Idle
                double dblDistance = clsRandom.GetRandom(random, dblRockMinDistance, dblRockMaxDistance, 0.1);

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

        // Returns scale for next split size and mutates enum to next smaller class.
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

        // Returns base world scale for a given rock size tier.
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
    }
}