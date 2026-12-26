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
            clsTrim trim = new clsTrim();
            ProcessRock(acTrans, acDb, displayCache, trim);

            clsUpdateUFO.Draw(acTrans, acDb, displayCache, trim);

            ProcessShip(acTrans, acDb, displayCache, trim);

            ProcessShield(acTrans, acDb, displayCache, trim);

            trim.DrawBorder(acTrans, acDb, displayCache);
            ProcessBullet(acTrans, acDb, acBlkTbl, displayCache);

            ProcessExplode(acTrans, acDb, acBlkTbl, displayCache);

            ProcessDebris(acTrans, acDb);

            ProcessBoundingBox(acTrans, acDb, displayCache);
        }

        // Uses blocks inside the border and pooled clipped outlines while rocks cross it.
        internal void ProcessRock(Transaction acTrans, Database acDb, clsBlockDisplayCache displayCache, clsTrim trim)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;
            clsCacheGetTrim trimCache = new clsCacheGetTrim(acTrans, acDb);
            clsUpdateMatrix matrix = new clsUpdateMatrix();
            List<EngineRock> active = new List<EngineRock>();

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
                    active.Add(engineRock);
                }

                clsGetBoundingBox bounds = new clsGetBoundingBox();
                foreach (EngineRock engineRock in active)
                {
                    List<EngineRock> overlapping = new List<EngineRock>();
                    if (StaticRock.rockOverlapMode != RockOverlapMode.None)
                        foreach (EngineRock other in active)
                            if (!ReferenceEquals(other, engineRock) &&
                                (StaticRock.rockOverlapMode == RockOverlapMode.Merge || other.depth > engineRock.depth) &&
                                bounds.BoundingBoxesOverlap(engineRock.lstBoundingBox, other.lstBoundingBox))
                                overlapping.Add(other);

                    bool visible = overlapping.Count == 0 && trim.IsInsideBorder(engineRock.lstBoundingBox);
                    if (overlapping.Count > 0)
                        trim.DrawOccludedRock(engineRock, overlapping, trimCache, StaticRock.rockOverlapMode == RockOverlapMode.Merge);
                    else if (!visible)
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
            StaticRock.engineBackGround.UpdateStarVisibility(acTrans, active, StaticRock.bolHideStarsBehindRocks, trim);
            trimCache.HideRemaining();
        }

        // Clips the independently rotating shield outlines using the same border as rocks.
        internal void ProcessShield(Transaction acTrans, Database acDb, clsBlockDisplayCache displayCache, clsTrim trim)
        {
            EngineShip engineShip = StaticRock.engineShip;
            clsCacheGetTrim trimCache = new clsCacheGetTrim(acTrans, acDb, "Shield", "Dashed", System.Math.Abs(engineShip.dblScale));
            clsGetBoundingBox boundingBox = new clsGetBoundingBox();
            clsGetMatrix3d matrix = new clsGetMatrix3d();
            for (int i = 0; i < engineShip.lstBlkRefShield.Count; i++)
            {
                BlockReference acBlkRef = engineShip.lstBlkRefShield[i];
                if (!acBlkRef.IsValid(acTrans))
                    continue;

                acBlkRef = (BlockReference)acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForRead);
                Point3d position = engineShip.ptBlockOrigin.ToPoint3d();
                double rotation = engineShip.lstRotationShield[i].ToRadians();
                bool active = engineShip.bolVisibleShield && !engineShip.bolExplode;
                bool visible = active;
                if (active)
                {
                    Matrix3d transform = matrix.CreateTransformMatrix(position, engineShip.lstRotationShield[i], engineShip.dblScale);
                    List<Point2d> points = matrix.SetPointMatrix(engineShip.lstLstOriginalShield[i], transform);
                    visible = trim.IsInsideBorder(boundingBox.GetBoundingBox(points));
                    if (!visible)
                        trim.DrawOutline(points, true, acBlkRef.ColorIndex,
                                         StaticRock.dblShipLineWidth * System.Math.Abs(engineShip.dblScale),
                                         trimCache, displayCache);
                }

                clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Ship(position, rotation, visible, active);
                if (!displayCache.NeedsUpdate(acBlkRef.ObjectId, state))
                    continue;

                acBlkRef.UpdateDisplay(position, rotation, visible, active);
                displayCache.Remember(acBlkRef.ObjectId, state);
            }
            trimCache.HideRemaining();
        }

        // Clips the hull and open thrust outline without changing their gameplay visibility.
        internal void ProcessShip(Transaction acTrans, Database acDb, clsBlockDisplayCache displayCache, clsTrim trim)
        {
            EngineShip engineShip = StaticRock.engineShip;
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

        // Refreshes active bullet references and reconciles every unused cached reference.
        internal void ProcessBullet(Transaction acTrans, Database acDb, BlockTable acBlkTbl, clsBlockDisplayCache displayCache)
        {
            clsCacheGetBullet cache = new clsCacheGetBullet();
            if (StaticRock.lstBullets != null)
            {
                for (int i = 0; i < StaticRock.lstBullets.Count; i++)
                {
                    EngineBullet engineBullet = StaticRock.lstBullets[i];
                    cache.GetBullet(acTrans, acDb, acBlkTbl, engineBullet.ptOrigin, engineBullet.intColor, displayCache);
                }
            }
            cache.ReleaseBullet(acTrans, acDb);
        }

        // Refreshes active explosion blocks and reconciles every unused cached reference.
        internal void ProcessExplode(Transaction acTrans, Database acDb, BlockTable acBlkTbl, clsBlockDisplayCache displayCache)
        {
            clsCacheGetExplode cache = new clsCacheGetExplode();
            if (StaticRock.lstExplode != null)
            {
                for (int i = 0; i < StaticRock.lstExplode.Count; i++)
                {
                    EngineExplode engineExplode = StaticRock.lstExplode[i];
                    cache.GetExplode(acTrans, acDb, acBlkTbl, engineExplode.ptOrigin, engineExplode.intColor, displayCache);
                }
            }
            cache.HideExplode(acTrans, acDb);
        }

        // Draws current ship debris and hides cached fragments unused by this frame.
        internal void ProcessDebris(Transaction acTrans, Database acDb)
        {
            clsCacheGetDebris cache = new clsCacheGetDebris();
            if (StaticRock.lstShipDebris != null)
            {
                List<Point2d> lstPoints = new List<Point2d>(2);
                for (int i = 0; i < StaticRock.lstShipDebris.Count; i++)
                {
                    EngineShipDebris shipDebris = StaticRock.lstShipDebris[i];
                    for (int j = 0; j < shipDebris.lstLine.Count; j++)
                    {
                        lstPoints.Clear();
                        lstPoints.Add(shipDebris.lstLine[j].ptStart);
                        lstPoints.Add(shipDebris.lstLine[j].ptEnd);
                        cache.GetDebris(acTrans, acDb, lstPoints, shipDebris.intColor, shipDebris.dblLineWidth);
                    }
                }
            }
            cache.HideUnusedDebris(acTrans, acDb);
        }

        // Draws collision bounding-box lines and hides unused cached segments.
        internal void ProcessBoundingBox(Transaction acTrans, Database acDb, clsBlockDisplayCache displayCache)
        {
            clsCacheGetBoundingBox cache = new clsCacheGetBoundingBox();
            if (StaticRock.lstBoundingBox != null && StaticRock.lstBoundingBox.Count > 0)
            {
                List<Point2d> lstPoints = new List<Point2d>(2);
                for (int i = 0; i < StaticRock.lstBoundingBox.Count; i++)
                {
                    EngineBoundingBox boundingBox = StaticRock.lstBoundingBox[i];
                    for (int j = 0; j < boundingBox.lstLine.Count; j++)
                    {
                        lstPoints.Clear();
                        lstPoints.Add(boundingBox.lstLine[j].ptStart);
                        lstPoints.Add(boundingBox.lstLine[j].ptEnd);
                        cache.GetBoundingBox(acTrans, acDb, lstPoints, boundingBox.intColor, 1, displayCache);
                    }
                }
                cache.HideRemaining(acTrans, acDb);
            }
            else
                cache.HideBoundingBox(acTrans, acDb);
        }
    }
}