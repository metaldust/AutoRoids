using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameLoop.Movement;
using System.Collections.Generic;

namespace AutoRoids.Engine.EngineUpdate
{
    internal class clsUpdateRock
    {
        // Advances each active rock along its angle and rotation, applying screen wrapping.
        internal void UpdateRockPosition()
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;

            if (lstEngineRock != null)
            {
                for (int i = 0; i < lstEngineRock.Count; i++)
                {
                    EngineRock engineRock = lstEngineRock[i];

                    engineRock.ptBlockOrigin =
                        engineRock.ptBlockOrigin.CalculatePoint(engineRock.dblAngle, engineRock.dblDistance);

                    engineRock.dblBlockRotation =
                        (engineRock.dblBlockRotation += engineRock.dblRotation).NormalizeAngle();

                    clsWrap clsWrap = new clsWrap();
                    clsWrap.WrapRock(ref engineRock);

                    lstEngineRock[i] = engineRock;
                }
            }
        }

        // Refreshes AutoCAD graphics for rocks, ship effects, projectiles, and debris.
        internal void UpdateGraphics(Transaction acTrans, Database acDb, BlockTable acBlkTbl, clsBlockDisplayCache displayCache)
        {
            ProcessRock(acTrans, acDb, displayCache);

            ProcessShip(acTrans, displayCache);

            ProcessShield(acTrans, displayCache);

            ProcessBullet(acTrans, acDb, acBlkTbl, displayCache);

            ProcessExplode(acTrans, acDb, acBlkTbl, displayCache);

            ProcessDebris(acTrans, acDb);

            ProcessBoundingBox(acTrans, acDb, displayCache);
        }

        // Updates visible rock blocks and removes rocks whose explosion animation is complete.
        internal void ProcessRock(Transaction acTrans, Database acDb, clsBlockDisplayCache displayCache)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;

            if (lstEngineRock != null)
            {
                for (int i = lstEngineRock.Count - 1; i >= 0; i--)
                {
                    EngineRock engineRock = lstEngineRock[i];
                    Point3d position = engineRock.ptBlockOrigin.ToPoint3d();
                    double rotation = engineRock.dblBlockRotation.ToRadians();
                    clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Rock(position, rotation);
                    if (!engineRock.bolExploded && engineRock.acBlkRef != null &&
                        !displayCache.NeedsUpdate(engineRock.acBlkRef.ObjectId, state))
                        continue;

                    if (engineRock.acBlkRef.IsValid(acTrans))
                    {
                        if (!engineRock.bolExploded)
                        {
                            BlockReference acBlkRef = (BlockReference)acTrans.GetObject(engineRock.acBlkRef.ObjectId, OpenMode.ForRead);
                            acBlkRef.UpdateDisplay(position, rotation, acBlkRef.Visible, true);
                            displayCache.Remember(acBlkRef.ObjectId, state);
                        }
                        else
                        {
                            clsCacheGetRock clsCacheGetRock = new clsCacheGetRock();
                            clsCacheGetRock.ReleaseRock(acTrans, acDb, engineRock.acBlkRef);
                            lstEngineRock.RemoveAt(i);
                        }
                    }
                }
            }
        }

        // Positions and rotates shield blocks according to their cached engine state.
        internal void ProcessShield(Transaction acTrans, clsBlockDisplayCache displayCache)
        {
            EngineShip EngineShip = StaticRock.engineShip;
            for (int i = 0; i < EngineShip.lstBlkRefShield.Count; i++)
            {
                BlockReference acBlkRef = EngineShip.lstBlkRefShield[i];
                Point3d position = EngineShip.ptBlockOrigin.ToPoint3d();
                double rotation = EngineShip.lstRotationShield[i].ToRadians();
                bool visible = EngineShip.bolVisibleShield;
                clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Ship(position, rotation, visible, visible);
                if (acBlkRef != null && !displayCache.NeedsUpdate(acBlkRef.ObjectId, state))
                    continue;
                if (acBlkRef.IsValid(acTrans))
                {
                    acBlkRef = (BlockReference)acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForRead);
                    acBlkRef.UpdateDisplay(position, rotation, visible, visible);
                    displayCache.Remember(acBlkRef.ObjectId, state);
                }
            }
        }

        // Updates ship and thrust block positions, rotations, and visibility.
        internal void ProcessShip(Transaction acTrans, clsBlockDisplayCache displayCache)
        {
            EngineShip EngineShip = StaticRock.engineShip;
            for (int i = 0; i < EngineShip.lstBlkRefShip.Count; i++)
            {
                BlockReference acBlkRef = EngineShip.lstBlkRefShip[i];
                Point3d position = EngineShip.ptBlockOrigin.ToPoint3d();
                double rotation = EngineShip.dblBlockRotation.ToRadians();
                bool visible = !EngineShip.bolExplode && (i != 1 || EngineShip.bolVisibleThrust);
                clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Ship(position, rotation, visible, true);
                if (acBlkRef != null && !displayCache.NeedsUpdate(acBlkRef.ObjectId, state))
                    continue;
                if (acBlkRef.IsValid(acTrans))
                {
                    acBlkRef = (BlockReference)acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForRead);
                    acBlkRef.UpdateDisplay(position, rotation, visible, true);
                    displayCache.Remember(acBlkRef.ObjectId, state);
                }
            }
        }

        // Hides released bullets and refreshes the active bullet block references.
        internal void ProcessBullet(Transaction acTrans, Database acDb, BlockTable acBlkTbl, clsBlockDisplayCache displayCache)
        {
            clsCacheGetBullet clsCacheGetBullet = new clsCacheGetBullet();
            clsCacheGetBullet.ReleaseBullet(acTrans);

            if (StaticRock.lstBullets != null)
            {
                for (int i = 0; i < StaticRock.lstBullets.Count; i++)
                {
                    EngineBullet engineBullet = StaticRock.lstBullets[i];

                    clsCacheGetBullet.GetBullet(acTrans, acDb, acBlkTbl, engineBullet.ptOrigin, engineBullet.intColor, displayCache);
                }
            }
        }

        // Refreshes cached explosion blocks from the current explosion list.
        internal void ProcessExplode(Transaction acTrans, Database acDb, BlockTable acBlkTbl, clsBlockDisplayCache displayCache)
        {
            if (StaticRock.lstExplode != null)
            {
                clsCacheGetExplode clsCacheGetExplode = new clsCacheGetExplode();
                clsCacheGetExplode.HideExplode(acTrans);

                for (int i = 0; i < StaticRock.lstExplode.Count; i++)
                {
                    EngineExplode engineExplode = StaticRock.lstExplode[i];

                    clsCacheGetExplode.GetExplode(acTrans, acDb, acBlkTbl, engineExplode.ptOrigin, engineExplode.intColor, displayCache);
                }
            }
        }

        // Draws or hides ship debris line segments in the game drawing.
        internal void ProcessDebris(Transaction acTrans, Database acDb)
        {
            clsCacheGetDebris clsCacheGetDebris = new clsCacheGetDebris();

            if (StaticRock.lstShipDebris != null)
            {
                if (StaticRock.lstShipDebris.Count > 0)
                {
                    List<Point2d> lstPoints = new List<Point2d>(2);
                    for (int i = 0; i < StaticRock.lstShipDebris.Count; i++)
                    {
                        EngineShipDebris ShipDebris = StaticRock.lstShipDebris[i];

                        for (int j = 0; j < ShipDebris.lstLine.Count; j++)
                        {
                            lstPoints.Clear();
                            lstPoints.Add(ShipDebris.lstLine[j].ptStart);
                            lstPoints.Add(ShipDebris.lstLine[j].ptEnd);
                            clsCacheGetDebris.GetDebris(acTrans, acDb, lstPoints, ShipDebris.intColor, ShipDebris.dblLineWidth);
                        }
                    }
                }
                else
                    clsCacheGetDebris.HideDebris(acTrans);
            }
        }

        // Draws collision bounding-box lines or hides unused cached segments.
        internal void ProcessBoundingBox(Transaction acTrans, Database acDb, clsBlockDisplayCache displayCache)
        {
            clsCacheGetBoundingBox clsCacheGetBoundingBox = new clsCacheGetBoundingBox();

            if (StaticRock.lstBoundingBox != null)
            {
                if (StaticRock.lstBoundingBox.Count > 0)
                {
                    clsCacheGetBoundingBox.HideRemaining(acTrans);
                    List<Point2d> lstPoints = new List<Point2d>(2);

                    for (int i = 0; i < StaticRock.lstBoundingBox.Count; i++)
                    {
                        EngineBoundingBox ShipDebris = StaticRock.lstBoundingBox[i];

                        for (int j = 0; j < ShipDebris.lstLine.Count; j++)
                        {
                            lstPoints.Clear();
                            lstPoints.Add(ShipDebris.lstLine[j].ptStart);
                            lstPoints.Add(ShipDebris.lstLine[j].ptEnd);
                            clsCacheGetBoundingBox.GetBoundingBox(acTrans, acDb, lstPoints, ShipDebris.intColor, 1, displayCache);
                        }
                    }
                }
                else
                    clsCacheGetBoundingBox.HideBoundingBox(acTrans);
            }
        }
    }
}