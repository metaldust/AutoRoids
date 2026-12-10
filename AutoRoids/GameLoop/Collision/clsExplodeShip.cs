using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using AutoRoids.Engine.EngineUpdate;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.GameLoop.Movement;
using AutoRoids.Gravity;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Collision
{
    // Drives ship explosion lifecycle: fragment generation, drift/rotation animation,
    // respawn reset, and player-life removal checks.
    internal class clsExplodeShip
    {
        private static List<List<Point2d>> _lstLstMyLine = new List<List<Point2d>>();
        private static readonly List<Double> _lstRotation = new List<double>();
        private static readonly List<Double> _lstOffset = new List<double>();
        private static double _dblDriftX;
        private static double _dblDriftY;
        private readonly clsGravityExplode _clsGravityExplode = new clsGravityExplode();

        // Public frame entry point while ship is in explosion state.
        internal void ExplodeShip(Transaction acTrans)
        {
            EngineShip engineShip = StaticRock.engineShip;

            ExplodeShip(engineShip, acTrans);
        }

        // Internal explosion state machine:
        // - initialize fragments and drift
        // - animate debris until timeout/center-clear
        // - restore ship baseline state and consume life
        private void ExplodeShip(EngineShip engineShip, Transaction acTrans)
        {
            clsCenterCollision clsCenterCollision = new clsCenterCollision();
            Point2d ptOrigin = engineShip.ptBlockOrigin;

            int intCount = engineShip.intExplode;

            if (intCount == 0)
            {
                _lstLstMyLine = SetRandomValues(engineShip);
                CaptureShipDrift();
            }

            if (intCount < 255 || clsCenterCollision.CheckIsCollision())
            {
                for (int i = 0; i < _lstLstMyLine.Count; i++)
                {
                    _lstLstMyLine[i] = Rotate(_lstLstMyLine[i], ptOrigin, _lstOffset[i], _lstRotation[i]);
                    ApplyDrift(_lstLstMyLine[i]);
                }

                DecayDrift();

                CreateShipDebris(_lstLstMyLine);

                engineShip.intExplode++;
            }
            else
            {
                engineShip.ptBlockOrigin = engineShip.ptStartOrigin;
                engineShip.dblCurrentRotation = engineShip.dblStartRotation;
                engineShip.bolExplode = false;
                engineShip.intExplode = 0;

                clsMoveShip.dblLocalAngle = 0.0;
                clsMoveShip.dblAccelerationAngle = 0.0;
                clsMoveShip.dblVelocity = 0.0;

                clsUpdatePlayer clsUpdatePlayer = new clsUpdatePlayer();

                if (clsUpdatePlayer.RemovePlayer(acTrans))
                    StaticRock.engineScore.bolReset = true;

                _dblDriftX = 0.0;
                _dblDriftY = 0.0;
            }
        }

        // Captures initial drift vector from gravity model at explosion start.
        private void CaptureShipDrift()
        {
            Point2d ptDrift = _clsGravityExplode.GetShipExplodeDrift();

            _dblDriftX = ptDrift.X;
            _dblDriftY = ptDrift.Y;
        }

        // Applies current frame drift vector to a debris segment.
        private void ApplyDrift(List<Point2d> lstMyLine)
        {
            for (int i = 0; i < lstMyLine.Count; i++)
                lstMyLine[i] = new Point2d(lstMyLine[i].X + _dblDriftX, lstMyLine[i].Y + _dblDriftY);
        }

        // Dampens drift over time for natural debris slow-down.
        private void DecayDrift()
        {
            _clsGravityExplode.DecayDebrisDrift(ref _dblDriftX, ref _dblDriftY);
        }

        // Pushes current debris lines into render/update cache.
        private void CreateShipDebris(List<List<Point2d>> lstLstMyLine)
        {
            List<GameLine> lstGameLine = new List<GameLine>();
            for (int i = 0; i < lstLstMyLine.Count; i++)
                lstGameLine.Add(new GameLine(lstLstMyLine[i][0], lstLstMyLine[i][1]));

            if (StaticRock.lstShipDebris == null)
                StaticRock.lstShipDebris = new List<EngineShipDebris>();

            StaticRock.lstShipDebris.Add(new EngineShipDebris(lstGameLine, 3, 1));
        }

        // Initializes per-segment random rotation and radial offset values.
        private List<List<Point2d>> SetRandomValues(EngineShip engineShip)
        {
            clsCreatePoints clsGeneratePoints = new clsCreatePoints();
            Random random = clsGeneratePoints.GetRandom();

            List<Point2d> lstMatrix = engineShip.lstLstMatrix3dShip[0];
            List<List<Point2d>> lstLstMyLine = lstMatrix.GroupIntoLines();

            _lstRotation.Clear();

            _lstOffset.Clear();

            for (int i = 0; i < lstLstMyLine.Count; i++)
                _lstRotation.Add(random.GetDouble(-1, 1));

            for (int i = 0; i < lstLstMyLine.Count; i++)
                _lstOffset.Add(random.GetDouble(0.1, 0.5));

            return lstLstMyLine;
        }

        // Applies outward translation from ship center plus local segment spin.
        private List<Point2d> Rotate(List<Point2d> lstMyLine, Point2d ptOrigin,
                                      double dblOffset, double dblRotation)
        {
            Point2d ptStart = lstMyLine[0];
            Point2d ptEnd = lstMyLine[1];

            Point2d ptMid = ptStart.GetMidPoint(ptEnd);
            double dblAngle = ptOrigin.GetAngle(ptMid);

            for (int k = 0; k < lstMyLine.Count; k++)
                lstMyLine[k] = lstMyLine[k].CalculatePoint(dblAngle, dblOffset);

            ptStart = lstMyLine[0];
            ptEnd = lstMyLine[1];

            ptMid = ptStart.GetMidPoint(ptEnd);

            RotatePoints(ref ptStart, ref ptEnd, ptMid, dblRotation);

            lstMyLine[0] = ptStart;
            lstMyLine[1] = ptEnd;

            return lstMyLine;
        }

        // Rotates one line segment around its midpoint.
        private void RotatePoints(ref Point2d start, ref Point2d end, Point2d midPoint, double angleInDegrees)
        {
            angleInDegrees = angleInDegrees.ToRadians();

            // Create a 2D rotation matrix around the midpoint
            Matrix3d rotationMatrix = Matrix3d.Rotation(angleInDegrees, Vector3d.ZAxis, midPoint.ToPoint3d());

            // Transform the start and end points using the rotation matrix
            Point3d rotatedStartPoint = start.ToPoint3d().TransformBy(rotationMatrix);
            Point3d rotatedEndPoint = end.ToPoint3d().TransformBy(rotationMatrix);

            start = rotatedStartPoint.ToPoint2d();
            end = rotatedEndPoint.ToPoint2d();
        }
    }
}