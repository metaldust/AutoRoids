using Autodesk.AutoCAD.Geometry;
using AutoRoids.GameLoop.Movement;
using AutoRoids.Common.Storage;

namespace AutoRoids.Gravity
{
    // Utility for explosion debris drift derived from current ship motion.
    internal class clsGravityExplode
    {
        internal double dblDebrisDecayFactor = 0.989;
        internal double dblDebrisDecayMin = 0.0005;

        // Returns initial debris drift vector using current ship heading and velocity.
        internal Point2d GetShipExplodeDrift()
        {
            clsReg clsReg = new clsReg();
            clsReg.GetShipThrust(out double dblThrust);

            double dblOffset = clsMoveShip.dblVelocity * dblThrust;
            dblOffset = System.Math.Min(dblOffset, dblThrust);

            double sa = System.Math.Sin(clsMoveShip.dblLocalAngle);
            double ca = System.Math.Cos(clsMoveShip.dblLocalAngle);

            return new Point2d(sa * dblOffset, -ca * dblOffset);
        }

        // Applies per-frame damping to debris drift; optional override can tune slowdown rate.
        internal void DecayDebrisDrift(ref double dblDriftX, ref double dblDriftY, double? dblDecayFactorOverride = null)
        {
            double dblDecayFactor = dblDecayFactorOverride ?? dblDebrisDecayFactor;
            dblDecayFactor = System.Math.Max(0.0, System.Math.Min(1.0, dblDecayFactor));

            dblDriftX *= dblDecayFactor;
            dblDriftY *= dblDecayFactor;

            if (System.Math.Abs(dblDriftX) < dblDebrisDecayMin)
                dblDriftX = 0.0;

            if (System.Math.Abs(dblDriftY) < dblDebrisDecayMin)
                dblDriftY = 0.0;
        }
    }
}