using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.UFO;
using AutoRoids.GameLoop.Collision;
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
                    engineRock.previousOrigin = engineRock.ptBlockOrigin;
                    engineRock.previousRotation = engineRock.dblBlockRotation;

                    engineRock.ptBlockOrigin =
                        engineRock.ptBlockOrigin.CalculatePoint(engineRock.dblAngle, engineRock.dblDistance);
                    engineRock.unwrappedOrigin = engineRock.ptBlockOrigin;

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

            clsUpdateUFO.Draw(acTrans, acDb, displayCache);

            ProcessShip(acTrans, acDb, displayCache);

            ProcessShield(acTrans, displayCache);

            ProcessBullet(acTrans, acDb, acBlkTbl, displayCache);

            ProcessExplode(acTrans, acDb, acBlkTbl, displayCache);

            ProcessDebris(acTrans, acDb);

            ProcessBoundingBox(acTrans, acDb, displayCache);
        }

        // Uses blocks inside the border and pooled clipped outlines while rocks cross it.
        internal void ProcessRock(Transaction acTrans, Database acDb, clsBlockDisplayCache displayCache)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;
            clsTrim trim = new clsTrim();
            clsCacheGetTrim trimCache = new clsCacheGetTrim(acTrans, acDb);
            clsUpdateMatrix matrix = new clsUpdateMatrix();

            if (lstEngineRock != null)
            {
                for (int i = lstEngineRock.Count - 1; i >= 0; i--)
                {
                    EngineRock engineRock = lstEngineRock[i];
                    if (!engineRock.acBlkRef.IsValid(acTrans))
                        continue;

                    if (engineRock.bolExploded)
                    {
                        new clsCacheGetRock().ReleaseRock(acTrans, acDb, engineRock.acBlkRef);
                        lstEngineRock.RemoveAt(i);
                        continue;
                    }

                    matrix.UpdateMatrix(ref engineRock);
                    bool visible = trim.IsInsideBorder(engineRock.lstBoundingBox);
                    if (!visible)
                        trim.DrawRock(engineRock, trimCache, displayCache);

                    Point3d position = engineRock.ptBlockOrigin.ToPoint3d();
                    double rotation = engineRock.dblBlockRotation.ToRadians();
                    clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Rock(position, rotation, visible);
                    if (!displayCache.NeedsUpdate(engineRock.acBlkRef.ObjectId, state))
                        continue;

                    BlockReference acBlkRef = (BlockReference)acTrans.GetObject(engineRock.acBlkRef.ObjectId, OpenMode.ForRead);
                    acBlkRef.UpdateDisplay(position, rotation, visible, true);
                    displayCache.Remember(acBlkRef.ObjectId, state);
                }
            }
            trimCache.HideRemaining();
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

        // Clips the hull and open thrust outline without changing their gameplay visibility.
        internal void ProcessShip(Transaction acTrans, Database acDb, clsBlockDisplayCache displayCache)
        {
            EngineShip engineShip = StaticRock.engineShip;
            clsTrim trim = new clsTrim();
            clsCacheGetTrim trimCache = new clsCacheGetTrim(acTrans, acDb, "Ship");
            clsGetBoundingBox boundingBox = new clsGetBoundingBox();
            if (!engineShip.bolExplode)
                new clsUpdateMatrix().UpdateMatrix(ref engineShip);

            for (int i = 0; i < engineShip.lstBlkRefShip.Count; i++)
            {
                BlockReference acBlkRef = engineShip.lstBlkRefShip[i];
                if (!acBlkRef.IsValid(acTrans))
                    continue;

                acBlkRef = (BlockReference)acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForRead);
                bool visible = !engineShip.bolExplode && (i != 1 || engineShip.bolVisibleThrust);
                if (visible)
                {
                    List<Point2d> points = engineShip.lstLstMatrix3dShip[i];
                    visible = trim.IsInsideBorder(boundingBox.GetBoundingBox(points));
                    if (!visible)
                        trim.DrawOutline(points, i != 1, acBlkRef.ColorIndex,
                                         StaticRock.dblShipLineWidth * System.Math.Abs(engineShip.dblScale),
                                         trimCache, displayCache);
                }

                Point3d position = engineShip.ptBlockOrigin.ToPoint3d();
                double rotation = engineShip.dblBlockRotation.ToRadians();
                clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Ship(position, rotation, visible, true);
                if (!displayCache.NeedsUpdate(acBlkRef.ObjectId, state))
                    continue;

                acBlkRef.UpdateDisplay(position, rotation, visible, true);
                displayCache.Remember(acBlkRef.ObjectId, state);
            }
            trimCache.HideRemaining();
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