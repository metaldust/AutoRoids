using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.GetPoints;
using AutoRoids.UserForm;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.Bounce
{
    internal class clsGenerateBall
    {
        private const int intSegments = BallPhysics.VertexCount;
        private readonly xmlAutoRoids _control;
        private readonly Stopwatch _frameWatch = new Stopwatch();
        private Document _document;
        private ObjectId _ballId = ObjectId.Null;
        private ObjectId _borderId = ObjectId.Null;
        private BallPhysics _physics;
        private static clsGenerateBall _activeBall;

        internal clsGenerateBall(xmlAutoRoids control)
        {
            _control = control;
            control.btnGenerateBall.Click += GenerateBall_Click;
            control.btnReset.Click += Reset_Click;
            control.Unloaded += Control_Unloaded;
        }

        private void GenerateBall_Click(object sender, RoutedEventArgs e)
        {
            Document document = Application.DocumentManager.MdiActiveDocument;
            if (document == null)
            {
                Application.ShowAlertDialog("Open a drawing before generating a ball.");
                return;
            }

            if (!document.Editor.IsQuiescent)
            {
                document.Editor.WriteMessage("\nFinish the current command before generating a ball.");
                return;
            }

            Stop();
            try
            {
                ErasePrevious();
                var border = new clsGetPointsBorder().GetBorder(1, true);
                var physics = new BallPhysics(border[0].X, border[1].X, border[0].Y, border[3].Y);
                ObjectId ballId;
                ObjectId borderId;
                using (DocumentLock documentLock = document.LockDocument())
                using (Transaction transaction = document.Database.TransactionManager.StartTransaction())
                {
                    var table = (BlockTable)transaction.GetObject(document.Database.BlockTableId, OpenMode.ForRead);
                    var modelSpace = (BlockTableRecord)transaction.GetObject(table[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
                    using (var outline = new Polyline(4))
                    {
                        outline.SetDatabaseDefaults(document.Database);
                        outline.Layer = "0";
                        outline.ColorIndex = 8;
                        for (int i = 0; i < 4; i++)
                            outline.AddVertexAt(i, border[i], 0, 0, 0);
                        outline.Closed = true;
                        borderId = modelSpace.AppendEntity(outline);
                        transaction.AddNewlyCreatedDBObject(outline, true);
                    }
                    using (var ball = new Polyline(intSegments))
                    {
                        ball.SetDatabaseDefaults(document.Database);
                        ball.Layer = "0";
                        ball.ColorIndex = 2;
                        for (int i = 0; i < intSegments; i++)
                            ball.AddVertexAt(i, GetVertex(physics, i), 0, 0, 0);
                        ball.Closed = true;
                        ballId = modelSpace.AppendEntity(ball);
                        transaction.AddNewlyCreatedDBObject(ball, true);
                    }
                    transaction.Commit();
                }

                _document = document;
                _ballId = ballId;
                _borderId = borderId;
                _physics = physics;
                _activeBall = this;
                Application.Idle += OnIdle;
                Application.DocumentManager.DocumentToBeDestroyed += DocumentToBeDestroyed;
                _frameWatch.Restart();
                document.Editor.WriteMessage("\nBall generated at (0,0): 16 segments, moving 10 units right and 10 units down per frame with border, base, solid, rock and ship bouncing that compresses and decompresses the contact side. Pause/Continue controls the animation.");
                document.Editor.Regen();
            }
            catch (Autodesk.AutoCAD.Runtime.Exception exception)
            {
                Stop();
                Application.ShowAlertDialog("Unable to generate the ball: " + exception.Message);
            }
        }

        private void OnIdle(object sender, EventArgs e)
        {
            if (Application.DocumentManager.MdiActiveDocument != _document ||
                !_document.Editor.IsQuiescent || _control.btnStop.Content.ToString() != "Pause")
            {
                _frameWatch.Restart();
                return;
            }
            if (_frameWatch.Elapsed.TotalMilliseconds < 1000.0 / 60.0)
                return;

            _frameWatch.Restart();
            try
            {
                if (_ballId.IsNull || !_ballId.IsValid || _ballId.IsErased)
                {
                    _document.Editor.WriteMessage("\nBall animation stopped: the ball was erased. Click Generate Ball to restart.");
                    Stop();
                    return;
                }

                using (DocumentLock documentLock = _document.LockDocument())
                using (Transaction transaction = _document.Database.TransactionManager.StartTransaction())
                {
                    var ball = (Polyline)transaction.GetObject(_ballId, OpenMode.ForWrite);
                    if (ball.NumberOfVertices != intSegments || !ball.Closed)
                    {
                        _document.Editor.WriteMessage("\nBall animation stopped: the polyline was edited. Click Generate Ball to restart.");
                        Stop();
                        return;
                    }
                    _physics.Squishiness = StaticRock.dblBallSquish;
                    _physics.AdvanceFrame(GetObstacles());
                    for (int i = 0; i < intSegments; i++)
                        ball.SetPointAt(i, GetVertex(_physics, i));
                    transaction.Commit();
                }
                Application.UpdateScreen();
            }
            catch (Autodesk.AutoCAD.Runtime.Exception exception)
            {
                Stop();
                Application.ShowAlertDialog("Ball animation stopped: " + exception.Message);
            }
        }

        private static List<double[]> GetObstacles()
        {
            var obstacles = new List<double[]>();
            if (StaticRock.lstEngineRock != null)
            {
                foreach (EngineRock rock in StaticRock.lstEngineRock)
                {
                    if (rock != null && !rock.bolExploded &&
                        (rock.enumType == enumType.Base || rock.enumType == enumType.Solid || rock.enumType == enumType.Rock))
                        AddObstacle(obstacles, rock.lstMatrix3d);
                }
            }

            EngineShip ship = StaticRock.engineShip;
            if (ship != null && !ship.bolExplode && ship.lstLstMatrix3dShip != null && ship.lstLstMatrix3dShip.Count > 0)
                AddObstacle(obstacles, ship.lstLstMatrix3dShip[0]);
            return obstacles;
        }

        private static void AddObstacle(List<double[]> obstacles, List<Point2d> points)
        {
            if (points == null || points.Count < 3)
                return;
            var coordinates = new double[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                coordinates[i * 2] = points[i].X;
                coordinates[i * 2 + 1] = points[i].Y;
            }
            obstacles.Add(coordinates);
        }

        private static Point2d GetVertex(BallPhysics physics, int index)
        {
            double x, y;
            physics.GetVertex(index, out x, out y);
            return new Point2d(x, y);
        }

        private void ErasePrevious()
        {
            if (_document == null)
                return;

            using (DocumentLock documentLock = _document.LockDocument())
            using (Transaction transaction = _document.Database.TransactionManager.StartTransaction())
            {
                foreach (ObjectId id in new[] { _ballId, _borderId })
                {
                    if (!id.IsNull && id.IsValid && !id.IsErased)
                        transaction.GetObject(id, OpenMode.ForWrite).Erase();
                }
                transaction.Commit();
            }
            Application.DocumentManager.DocumentToBeDestroyed -= DocumentToBeDestroyed;
            _ballId = ObjectId.Null;
            _borderId = ObjectId.Null;
            _document = null;
        }

        private void Stop()
        {
            Application.Idle -= OnIdle;
            _frameWatch.Reset();
            if (_activeBall == this) _activeBall = null;
        }

        internal static void UpdateBallContact(ref EngineRock rock)
        {
            if (rock.enumType != enumType.Rock || rock.bolExploded)
                return;
            clsGenerateBall ball = _activeBall;
            if (!StaticRock.bolRockPhysics || StaticRock.dblBallSquish <= 0.0 || ball == null ||
                ball._document != Application.DocumentManager.MdiActiveDocument ||
                rock.Physics.ConstrainingPair || rock.Physics.ConstrainingBorder)
            {
                rock.Physics.ClearBallContact();
                return;
            }

            var matrix = new Common.Formulas.clsUpdateMatrix();
            matrix.UpdateMatrix(ref rock, false);
            var coordinates = new List<double[]>();
            AddObstacle(coordinates, rock.lstMatrix3d);
            if (coordinates.Count == 0)
                return;
            double closestX, closestY;
            double distance = BallPhysics.GetClosestPoint(coordinates[0], ball._physics.X, ball._physics.Y,
                out closestX, out closestY);
            double nx = closestX - ball._physics.X, ny = closestY - ball._physics.Y;
            double length = Math.Sqrt(nx * nx + ny * ny);
            if (length > 1e-9 && distance <= ball._physics.Support(nx / length, ny / length) + 0.5)
            {
                var surface = new List<Point2d>();
                for (int i = 0; i < intSegments; i++) surface.Add(GetVertex(ball._physics, i));
                rock.Physics.SetBallContact(surface, -nx / length, -ny / length);
            }
            else
                rock.Physics.ClearBallContact();
            matrix.UpdateMatrix(ref rock);
            rock.lstBoundingBox = new Common.Formulas.clsGetBoundingBox().GetBoundingBox(rock.lstMatrix3d);
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            Stop();
            try
            {
                ErasePrevious();
            }
            catch (Autodesk.AutoCAD.Runtime.Exception exception)
            {
                Application.ShowAlertDialog("Unable to remove the previous ball: " + exception.Message);
            }
        }

        private void Control_Unloaded(object sender, RoutedEventArgs e)
        {
            Reset_Click(sender, e);
        }

        private void DocumentToBeDestroyed(object sender, DocumentCollectionEventArgs e)
        {
            if (e.Document != _document)
                return;
            Stop();
            Application.DocumentManager.DocumentToBeDestroyed -= DocumentToBeDestroyed;
            _document = null;
            _ballId = ObjectId.Null;
            _borderId = ObjectId.Null;
        }

        internal sealed class RockSquash
        {
            private double _compression;
            private double _velocity;
            private double _contactX = 1.0;
            private double _contactY;
            private double _loadingTime;
            private double _targetCompression;
            internal double BorderX { get; private set; }
            internal double BorderY { get; private set; }
            internal bool HoldingBorder { get; private set; }
            internal bool HoldingPair { get; private set; }
            internal bool ConstrainingBorder { get { return _constrainBorder; } }
            internal bool ConstrainingPair { get; private set; }
            private bool _constrainBorder;
            private bool _wallGuard;
            private double _wallX;
            private double _wallY;
            private List<Point2d> _pairSurface;
            private double _pairShare;
            private bool _ballContact;
            private readonly List<Vector2d> _offsets = new List<Vector2d>();
            private readonly List<Vector2d> _offsetVelocities = new List<Vector2d>();
            private double _offsetRotation;

            internal static double BounceCompression(double squishiness)
            {
                return BallPhysics.dblBounceCompression * BallPhysics.CompressionSoftness(squishiness);
            }

            internal void BeginBorder(double x, double y, double wallX, double wallY)
            {
                BorderX = x;
                BorderY = y;
                _wallX = wallX;
                _wallY = wallY;
                double length = Math.Sqrt(x * x + y * y);
                _contactX = x / length;
                _contactY = y / length;
                _loadingTime = 0.0;
                _velocity = 0.0;
                HoldingBorder = true;
                _constrainBorder = true;
                _wallGuard = false;
            }

            internal void SetBorderCompression(double compression, double squishiness)
            {
                _compression = Math.Max(0.0, Math.Min(BounceCompression(squishiness), compression));
                _velocity = 0.0;
            }

            internal void ReleaseBorder()
            {
                HoldingBorder = false;
            }

            internal void ClearBorder()
            {
                HoldingBorder = false;
                _constrainBorder = false;
                _wallGuard = false;
            }

            internal void FinishBorder()
            {
                ClearBorder();
                // The recovering dent can overshoot outward while the rock is still beside the wall.
                _wallGuard = true;
                if (_loadingTime <= 0.0)
                {
                    _compression = 0.0;
                    _velocity = 0.0;
                }
            }

            internal void BeginPair(double contactX, double contactY)
            {
                _contactX = contactX;
                _contactY = contactY;
                _compression = 0.0;
                _velocity = 0.0;
                _loadingTime = 0.0;
                HoldingPair = true;
                ConstrainingPair = true;
            }

            internal void SetPairSurface(List<Point2d> surface, double share)
            {
                _pairSurface = new List<Point2d>(surface);
                _pairShare = share;
            }

            internal void SetPairCompression(double compression, double squishiness)
            {
                _compression = Math.Max(0.0, Math.Min(BounceCompression(squishiness), compression));
                _velocity = 0.0;
            }

            internal void SetBallContact(List<Point2d> surface, double nx, double ny)
            {
                _ballContact = true;
                _contactX = nx;
                _contactY = ny;
                SetPairSurface(surface, 1.0);
            }

            internal void ClearBallContact()
            {
                _ballContact = false;
            }

            internal void EndPair()
            {
                HoldingPair = false;
            }

            internal void FinishPair()
            {
                HoldingPair = false;
                ConstrainingPair = false;
                _pairSurface = null;
                if (!_constrainBorder)
                {
                    _compression = 0.0;
                    _velocity = 0.0;
                }
            }

            internal void Advance(bool enabled, double squishiness, double elapsedSeconds)
            {
                if (!enabled || squishiness == 0.0)
                {
                    _compression = 0.0;
                    _velocity = 0.0;
                    _loadingTime = 0.0;
                    HoldingPair = false;
                    ConstrainingPair = false;
                    _ballContact = false;
                    _pairSurface = null;
                    _offsets.Clear();
                    _offsetVelocities.Clear();
                    ClearBorder();
                    return;
                }
                double softness = BallPhysics.CompressionSoftness(squishiness);
                double springRate = BallPhysics.SpringRate(squishiness);
                double stiffness = BallPhysics.dblSpringStiffness * springRate * springRate;
                double remaining = Math.Max(0.0, Math.Min(0.1, elapsedSeconds));
                while (remaining > 1e-9)
                {
                    double step = Math.Min(1.0 / 60.0, remaining);
                    double frameStep = step * 60.0;
                    double damping = Math.Pow(BallPhysics.dblSpringDamping, frameStep * springRate);
                    if (!HoldingBorder && !HoldingPair)
                    {
                        for (int i = 0; i < _offsets.Count; i++)
                        {
                            Vector2d offset = _offsets[i];
                            Vector2d velocity = _offsetVelocities[i];
                            velocity = (velocity - offset * (stiffness * 60.0 * frameStep)) * damping;
                            offset += velocity * step;
                            if (offset.Length < 0.001 && velocity.Length < 0.001)
                            {
                                offset = new Vector2d(0.0, 0.0);
                                velocity = new Vector2d(0.0, 0.0);
                            }
                            _offsets[i] = offset;
                            _offsetVelocities[i] = velocity;
                        }
                    }
                    if (_loadingTime > 0.0)
                    {
                        double loadingStep = Math.Min(step, _loadingTime);
                        _compression += (_targetCompression - _compression) *
                            (1.0 - Math.Exp(-25.0 * loadingStep));
                        _velocity = 0.0;
                        _loadingTime = Math.Max(0.0, _loadingTime - loadingStep);
                        step = loadingStep;
                    }
                    else if (!HoldingBorder && !HoldingPair)
                    {
                        _velocity = (_velocity - _compression * stiffness * 60.0 * frameStep) * damping;
                        _compression += _velocity * step;
                    }
                    _compression = Math.Max(BallPhysics.dblMinCompression * softness,
                        Math.Min(BallPhysics.dblMaxCompression * softness, _compression));
                    remaining -= step;
                }
            }

            internal void Impact(double contactX, double contactY, double squishiness)
            {
                double length = Math.Sqrt(contactX * contactX + contactY * contactY);
                if (length <= 1e-9 || squishiness == 0.0 || HoldingBorder || ConstrainingPair)
                    return;
                _contactX = contactX / length;
                _contactY = contactY / length;
                _targetCompression = BounceCompression(squishiness);
                _loadingTime = 0.12;
            }

            internal void Apply(List<Point2d> vertices, Point2d center, double rotation = 0.0)
            {
                double angle = (rotation - _offsetRotation) * Math.PI / 180.0;
                double cos = Math.Cos(angle), sin = Math.Sin(angle);
                for (int i = 0; i < _offsets.Count; i++)
                {
                    Vector2d offset = _offsets[i], velocity = _offsetVelocities[i];
                    _offsets[i] = new Vector2d(offset.X * cos - offset.Y * sin, offset.X * sin + offset.Y * cos);
                    _offsetVelocities[i] = new Vector2d(velocity.X * cos - velocity.Y * sin, velocity.X * sin + velocity.Y * cos);
                }
                _offsetRotation = rotation;
                if (_constrainBorder || ConstrainingPair || _ballContact)
                {
                    var original = new List<Point2d>(vertices);
                    if (_constrainBorder) ApplyBorder(vertices);
                    else ApplyPair(vertices);
                    while (_offsets.Count < vertices.Count)
                    {
                        _offsets.Add(new Vector2d(0.0, 0.0));
                        _offsetVelocities.Add(new Vector2d(0.0, 0.0));
                    }
                    for (int i = 0; i < vertices.Count; i++)
                    {
                        Vector2d target = vertices[i] - original[i];
                        // Unloading keeps the stored dent until the spring can recover it.
                        if (!HoldingBorder && !HoldingPair && target.Length < _offsets[i].Length)
                            vertices[i] = original[i] + _offsets[i];
                        else
                            _offsets[i] = target;
                    }
                    PreserveBody(vertices, original, center);
                    // Safeguards may reduce the dent, but cannot move geometry through the wall.
                    if (_constrainBorder) ClampToBorder(vertices);
                    for (int i = 0; i < vertices.Count; i++)
                        _offsets[i] = vertices[i] - original[i];
                    return;
                }
                if (_offsets.Count > 0)
                {
                    var original = new List<Point2d>(vertices);
                    for (int i = 0; i < vertices.Count && i < _offsets.Count; i++)
                        vertices[i] += _offsets[i];
                    PreserveBody(vertices, original, center);
                    if (_wallGuard) ClampToBorder(vertices);
                    return;
                }
                if (_compression == 0.0)
                    return;
                double support = 0.0;
                foreach (Point2d vertex in vertices)
                    support = Math.Max(support, (vertex.X - center.X) * _contactX +
                                               (vertex.Y - center.Y) * _contactY);
                double contactLimit = support * BallPhysics.GetSquashFactor(support * _contactX,
                    support * _contactY, support, _contactX, _contactY, _compression);
                for (int i = 0; i < vertices.Count; i++)
                {
                    double x = vertices[i].X - center.X;
                    double y = vertices[i].Y - center.Y;
                    double factor = BallPhysics.GetSquashFactor(x, y, support,
                        _contactX, _contactY, _compression);
                    if (_compression > 0.0)
                    {
                        double projection = x * _contactX + y * _contactY;
                        double lengthSquared = x * x + y * y;
                        double transverse = lengthSquared > 1e-9
                            ? Math.Max(0.0, 1.0 - projection * projection / lengthSquared) : 0.0;
                        // A direction-dependent bulge bends subdivided straight edges between their corners.
                        factor *= 1.0 + 0.65 * _compression * transverse;
                        if (projection > 0.0)
                            factor = Math.Min(factor, contactLimit / projection);
                    }
                    double contactProjection = x * _contactX + y * _contactY;
                    double weight = support > 1e-9
                        ? Math.Max(0.0, Math.Min(1.0, contactProjection / support)) : 0.0;
                    weight = weight * weight * (3.0 - 2.0 * weight);
                    factor = 1.0 + (factor - 1.0) * weight;
                    double vertexX = center.X + x * factor;
                    double vertexY = center.Y + y * factor;
                    vertices[i] = new Point2d(vertexX, vertexY);
                }
            }

            private static double SignedArea(List<Point2d> vertices, Point2d center)
            {
                double area = 0.0;
                for (int i = 0; i < vertices.Count; i++)
                {
                    Point2d a = vertices[i], b = vertices[(i + 1) % vertices.Count];
                    area += (a.X - center.X) * (b.Y - center.Y) - (b.X - center.X) * (a.Y - center.Y);
                }
                return area * 0.5;
            }

            private static void PreserveBody(List<Point2d> vertices, List<Point2d> original, Point2d center)
            {
                if (vertices.Count < 3)
                    return;
                double radius = 0.0;
                foreach (Point2d vertex in original)
                    radius = Math.Max(radius, (vertex - center).Length);
                double softness = BallPhysics.CompressionSoftness(StaticRock.dblBallSquish);
                double limit = radius * BallPhysics.dblMaxCompression * softness;
                double minimumArea = 0.90 - 0.10 * softness;
                double minimumEdge = 0.80 - 0.15 * softness;
                var offsets = new List<Vector2d>(vertices.Count);
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector2d offset = vertices[i] - original[i];
                    if (offset.Length > limit && offset.Length > 1e-9)
                        offset *= limit / offset.Length;
                    offsets.Add(offset);
                }
                double originalArea = SignedArea(original, center);
                double scale = 1.0;
                for (int pass = 0; pass < 20; pass++)
                {
                    for (int i = 0; i < vertices.Count; i++) vertices[i] = original[i] + offsets[i] * scale;
                    bool valid = SignedArea(vertices, center) * Math.Sign(originalArea) >= Math.Abs(originalArea) * minimumArea;
                    for (int i = 0; valid && i < vertices.Count; i++)
                    {
                        int next = (i + 1) % vertices.Count;
                        valid = (vertices[next] - vertices[i]).Length >= (original[next] - original[i]).Length * minimumEdge;
                    }
                    if (valid) return;
                    scale *= 0.5;
                }
                for (int i = 0; i < vertices.Count; i++) vertices[i] = original[i];
            }

            private void ApplyPair(List<Point2d> vertices)
            {
                if (vertices.Count == 0)
                    return;
                double min = vertices[0].X * _contactX + vertices[0].Y * _contactY;
                double max = min;
                foreach (Point2d vertex in vertices)
                {
                    double projection = vertex.X * _contactX + vertex.Y * _contactY;
                    min = Math.Min(min, projection);
                    max = Math.Max(max, projection);
                }
                if (_pairSurface == null || _pairSurface.Count < 3)
                    return;
                var original = new List<Point2d>(vertices);
                for (int i = 0; i < vertices.Count; i++)
                {
                    Point2d vertex = vertices[i];
                    double projection = vertex.X * _contactX + vertex.Y * _contactY;
                    double transverse = -vertex.X * _contactY + vertex.Y * _contactX;
                    double obstacle = ProfileSupport(_pairSurface, transverse, false);
                    double support = ProfileSupport(original, transverse, true);
                    if (double.IsInfinity(obstacle) || double.IsInfinity(support) || support <= obstacle)
                        continue;
                    double plane = support - (support - obstacle) * _pairShare;
                    double shift = DeformBorderCoordinate(projection, min, support, 1.0, plane) - projection;
                    vertices[i] = new Point2d(vertex.X + shift * _contactX, vertex.Y + shift * _contactY);
                }
            }

            internal static double PairPenetration(List<Point2d> first, List<Point2d> second, double nx, double ny)
            {
                var profile = new RockSquash { _contactX = nx, _contactY = ny };
                double depth = 0.0;
                foreach (List<Point2d> polygon in new[] { first, second })
                    foreach (Point2d point in polygon)
                    {
                        double transverse = -point.X * ny + point.Y * nx;
                        double front = profile.ProfileSupport(first, transverse, true);
                        double back = profile.ProfileSupport(second, transverse, false);
                        if (!double.IsInfinity(front) && !double.IsInfinity(back))
                            depth = Math.Max(depth, front - back);
                    }
                return depth;
            }

            private double ProfileSupport(List<Point2d> polygon, double transverse, bool maximum)
            {
                double result = maximum ? double.NegativeInfinity : double.PositiveInfinity;
                for (int i = 0; i < polygon.Count; i++)
                {
                    Point2d a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                    double ta = -a.X * _contactY + a.Y * _contactX;
                    double tb = -b.X * _contactY + b.Y * _contactX;
                    if (transverse < Math.Min(ta, tb) - 1e-9 || transverse > Math.Max(ta, tb) + 1e-9)
                        continue;
                    double pa = a.X * _contactX + a.Y * _contactY;
                    double pb = b.X * _contactX + b.Y * _contactY;
                    double value;
                    if (Math.Abs(tb - ta) < 1e-9)
                        value = maximum ? Math.Max(pa, pb) : Math.Min(pa, pb);
                    else
                        value = pa + (pb - pa) * Math.Max(0.0, Math.Min(1.0, (transverse - ta) / (tb - ta)));
                    result = maximum ? Math.Max(result, value) : Math.Min(result, value);
                }
                return result;
            }

            private void ApplyBorder(List<Point2d> vertices)
            {
                if (vertices.Count == 0)
                    return;

                double minX = vertices[0].X, maxX = minX;
                double minY = vertices[0].Y, maxY = minY;
                foreach (Point2d vertex in vertices)
                {
                    minX = Math.Min(minX, vertex.X);
                    maxX = Math.Max(maxX, vertex.X);
                    minY = Math.Min(minY, vertex.Y);
                    maxY = Math.Max(maxY, vertex.Y);
                }

                var undeformed = new List<Point2d>(vertices);
                for (int i = 0; i < vertices.Count; i++)
                {
                    Point2d vertex = vertices[i];
                    vertices[i] = new Point2d(
                        DeformBorderCoordinate(vertex.X, minX, maxX, BorderX, _wallX),
                        DeformBorderCoordinate(vertex.Y, minY, maxY, BorderY, _wallY));
                }

                // Like the ball, a single-wall squash bulges sideways to keep its body area.
                if ((BorderX == 0.0) == (BorderY == 0.0))
                    return;
                var origin = new Point2d((minX + maxX) * 0.5, (minY + maxY) * 0.5);
                double before = Math.Abs(SignedArea(undeformed, origin));
                double after = Math.Abs(SignedArea(vertices, origin));
                if (after <= 1e-9 || after >= before)
                    return;
                double scale = Math.Min(1.5, before / after);
                for (int i = 0; i < vertices.Count; i++)
                {
                    Point2d vertex = vertices[i];
                    vertices[i] = BorderX != 0.0
                        ? new Point2d(vertex.X, origin.Y + (vertex.Y - origin.Y) * scale)
                        : new Point2d(origin.X + (vertex.X - origin.X) * scale, vertex.Y);
                }
            }

            private void ClampToBorder(List<Point2d> vertices)
            {
                for (int i = 0; i < vertices.Count; i++)
                {
                    double x = vertices[i].X, y = vertices[i].Y;
                    if (BorderX > 0.0) x = Math.Min(x, _wallX);
                    else if (BorderX < 0.0) x = Math.Max(x, _wallX);
                    if (BorderY > 0.0) y = Math.Min(y, _wallY);
                    else if (BorderY < 0.0) y = Math.Max(y, _wallY);
                    vertices[i] = new Point2d(x, y);
                }
            }

            private static double DeformBorderCoordinate(double value, double min, double max,
                double direction, double wall)
            {
                double width = max - min;
                if (direction == 0.0 || width <= 1e-9)
                    return value;

                double penetration = direction > 0.0 ? max - wall : wall - min;
                if (penetration <= 0.0)
                    return value;

                double influence = Math.Min(width, Math.Max(width * 0.5, penetration / 0.8));
                double distance = direction > 0.0 ? value - (max - influence) : (min + influence) - value;
                double weight = Math.Max(0.0, Math.Min(1.0, distance / influence));
                // Limit the exponent so neighboring vertices cannot reverse order.
                double exponent = Math.Max(1.0, Math.Min(2.0, 0.9 * influence / penetration));
                double deformed = value - direction * penetration * Math.Pow(weight, exponent);
                return direction > 0.0 ? Math.Min(deformed, wall) : Math.Max(deformed, wall);
            }
        }

        internal static void SquashRock(EngineRock rock, double contactX, double contactY)
        {
            if (StaticRock.bolRockPhysics && !rock.bolExploded && rock.enumType == enumType.Rock)
                rock.Physics.Impact(contactX, contactY, StaticRock.dblBallSquish);
        }

        // While touching, vertices on the contact side are pressed flat onto the surface (area preserved).
        // The ball bounces at peak compression, decompresses as it leaves, then a damped spring rebounds the contact side.
        internal sealed class BallPhysics
        {
            internal const int VertexCount = 16;
            private const double dblRadius = 100.0;
            internal const double dblMaxSquishiness = 20.0;
            internal const double dblBounceCompression = 0.30;
            internal const double dblMaxCompression = 0.35;
            internal const double dblMinCompression = -0.15;
            private double _squishiness = 1.0;
            internal const double dblSpringStiffness = 0.20;
            internal const double dblSpringDamping = 0.75;
            private static readonly double[] _cos = new double[VertexCount];
            private static readonly double[] _sin = new double[VertexCount];
            private readonly double _left;
            private readonly double _right;
            private readonly double _bottom;
            private readonly double _top;
            private readonly double[] _offsetX = new double[VertexCount];
            private readonly double[] _offsetY = new double[VertexCount];
            private double _velocityX = 10.0;
            private double _velocityY = -10.0;
            private double _contactX = 1.0;
            private double _contactY;
            private double _compression;
            private double _compressionVelocity;

            private struct Contact
            {
                internal double PointX;
                internal double PointY;
                internal double NormalX;
                internal double NormalY;
                internal double Distance;
            }

            static BallPhysics()
            {
                for (int i = 0; i < VertexCount; i++)
                {
                    double angle = i * 2.0 * Math.PI / VertexCount;
                    _cos[i] = Math.Cos(angle);
                    _sin[i] = Math.Sin(angle);
                }
            }

            internal double X { get; private set; }
            internal double Y { get; private set; }
            internal double Compression { get { return _compression; } }

            // Values above 2 increase softness without allowing the contact side to invert.
            internal double Squishiness
            {
                get { return _squishiness; }
                set
                {
                    double squishiness = double.IsNaN(value) ? 1.0 : Math.Max(0.0, Math.Min(dblMaxSquishiness, value));
                    if (squishiness == _squishiness)
                        return;
                    _squishiness = squishiness;
                    SetCompression(_compression);
                }
            }

            internal static double CompressionSoftness(double squishiness)
            {
                double value = Math.Max(0.0, Math.Min(dblMaxSquishiness, squishiness));
                double extra = Math.Max(0.0, value - 2.0);
                return value <= 2.0 ? value : 2.0 + 0.60 * extra / (4.0 + extra);
            }

            internal static double SpringRate(double squishiness)
            {
                double value = Math.Max(0.0, Math.Min(dblMaxSquishiness, squishiness));
                return 1.0 / Math.Sqrt(1.0 + Math.Max(0.0, value - 2.0));
            }

            private double BounceCompression { get { return dblBounceCompression * CompressionSoftness(_squishiness); } }
            private double MaxCompression { get { return dblMaxCompression * CompressionSoftness(_squishiness); } }
            private double MinCompression { get { return dblMinCompression * CompressionSoftness(_squishiness); } }

            internal BallPhysics(double left, double right, double bottom, double top)
            {
                double reach = dblRadius * 1.5;
                if (left > -reach || right < reach || bottom > -reach || top < reach)
                    throw new ArgumentException("The border must contain the ball at (0,0), including its deformation.");
                _left = left;
                _right = right;
                _bottom = bottom;
                _top = top;
                UpdateShape();
            }

            internal void GetVertex(int index, out double x, out double y)
            {
                x = X + _offsetX[index];
                y = Y + _offsetY[index];
            }

            internal void AdvanceFrame(IEnumerable<double[]> obstacles = null)
            {
                double previous = _compression;
                X += _velocityX;
                Y += _velocityY;

                if (CompressAgainstContact(obstacles))
                {
                    _compressionVelocity = _compression - previous;
                }
                else
                {
                    double springRate = SpringRate(_squishiness);
                    _compressionVelocity = (_compressionVelocity - _compression * dblSpringStiffness * springRate * springRate) *
                        Math.Pow(dblSpringDamping, springRate);
                    SetCompression(_compression + _compressionVelocity);
                }

                for (int pass = 0; pass < 4 && PushOut(obstacles); pass++)
                {
                }
            }

            private bool CompressAgainstContact(IEnumerable<double[]> obstacles)
            {
                bool found = false;
                Contact best = new Contact();
                foreach (Contact contact in GetContacts(obstacles))
                {
                    if (contact.Distance < dblRadius && (!found || contact.Distance < best.Distance))
                    {
                        best = contact;
                        found = true;
                    }
                }
                if (!found)
                    return false;

                _contactX = -best.NormalX;
                _contactY = -best.NormalY;
                double compression = SolveCompression(best.Distance);
                double dot = _velocityX * best.NormalX + _velocityY * best.NormalY;
                if (dot < 0.0 && compression >= BounceCompression)
                {
                    compression = BounceCompression;
                    _velocityX -= 2.0 * dot * best.NormalX;
                    _velocityY -= 2.0 * dot * best.NormalY;
                }
                SetCompression(compression);

                double support = Support(-best.NormalX, -best.NormalY);
                X = best.PointX + best.NormalX * support;
                Y = best.PointY + best.NormalY * support;
                return true;
            }

            private bool PushOut(IEnumerable<double[]> obstacles)
            {
                bool found = false;
                double bestDepth = 1e-9;
                Contact best = new Contact();
                foreach (Contact contact in GetContacts(obstacles))
                {
                    double depth = Support(-contact.NormalX, -contact.NormalY) - contact.Distance;
                    if (depth > bestDepth)
                    {
                        bestDepth = depth;
                        best = contact;
                        found = true;
                    }
                }
                if (!found)
                    return false;

                X += best.NormalX * bestDepth;
                Y += best.NormalY * bestDepth;
                double dot = _velocityX * best.NormalX + _velocityY * best.NormalY;
                if (dot < 0.0)
                {
                    _velocityX -= 2.0 * dot * best.NormalX;
                    _velocityY -= 2.0 * dot * best.NormalY;
                }
                return true;
            }

            private List<Contact> GetContacts(IEnumerable<double[]> obstacles)
            {
                var contacts = new List<Contact>
                {
                    new Contact { PointX = _left, PointY = Y, NormalX = 1.0, Distance = X - _left },
                    new Contact { PointX = _right, PointY = Y, NormalX = -1.0, Distance = _right - X },
                    new Contact { PointX = X, PointY = _bottom, NormalY = 1.0, Distance = Y - _bottom },
                    new Contact { PointX = X, PointY = _top, NormalY = -1.0, Distance = _top - Y }
                };
                if (obstacles == null)
                    return contacts;

                foreach (double[] polygon in obstacles)
                {
                    if (polygon == null || polygon.Length < 6)
                        continue;

                    double closestX, closestY;
                    double distance = GetClosestPoint(polygon, X, Y, out closestX, out closestY);
                    bool inside = IsInside(polygon, X, Y);
                    double nx, ny;
                    if (distance > 1e-9)
                    {
                        nx = (inside ? closestX - X : X - closestX) / distance;
                        ny = (inside ? closestY - Y : Y - closestY) / distance;
                    }
                    else
                    {
                        double speed = Math.Sqrt(_velocityX * _velocityX + _velocityY * _velocityY);
                        nx = speed > 0.0 ? -_velocityX / speed : 0.0;
                        ny = speed > 0.0 ? -_velocityY / speed : 1.0;
                    }
                    contacts.Add(new Contact
                    {
                        PointX = closestX,
                        PointY = closestY,
                        NormalX = nx,
                        NormalY = ny,
                        Distance = inside ? -distance : distance
                    });
                }
                return contacts;
            }

            // Finds the compression whose flattened side lies exactly at the contact distance.
            private double SolveCompression(double distance)
            {
                if (distance >= dblRadius)
                    return 0.0;
                double compression = Math.Max(0.0, Math.Min(MaxCompression, 1.0 - distance / dblRadius));
                for (int i = 0; i < 8; i++)
                    compression = Math.Min(MaxCompression, Math.Max(0.0, 1.0 - distance / (GetAreaScale(compression) * dblRadius)));
                return compression;
            }

            // Scale that keeps a circle with a flattened cap at the original circle's area.
            private static double GetAreaScale(double compression)
            {
                if (compression <= 0.0)
                    return 1.0;
                double h = 1.0 - compression;
                double cap = Math.Acos(h) - h * Math.Sqrt(1.0 - h * h);
                return Math.Sqrt(Math.PI / (Math.PI - cap));
            }

            private void SetCompression(double compression)
            {
                _compression = Math.Max(MinCompression, Math.Min(MaxCompression, compression));
                UpdateShape();
            }

            internal static double GetSquashFactor(double x, double y, double support,
                double contactX, double contactY, double compression)
            {
                double projection = x * contactX + y * contactY;
                if (compression >= 0.0)
                {
                    double flat = support * (1.0 - compression);
                    return GetAreaScale(compression) * (projection > flat ? flat / projection : 1.0);
                }
                double length = Math.Sqrt(x * x + y * y);
                double alignment = length > 1e-9 ? Math.Max(0.0, projection / length) : 0.0;
                return 1.0 - compression * alignment * alignment;
            }

            private void UpdateShape()
            {
                for (int i = 0; i < VertexCount; i++)
                {
                    double factor = GetSquashFactor(dblRadius * _cos[i], dblRadius * _sin[i],
                        dblRadius, _contactX, _contactY, _compression);
                    _offsetX[i] = factor * dblRadius * _cos[i];
                    _offsetY[i] = factor * dblRadius * _sin[i];
                }
            }

            internal double Support(double directionX, double directionY)
            {
                double support = double.MinValue;
                for (int i = 0; i < VertexCount; i++)
                    support = Math.Max(support, _offsetX[i] * directionX + _offsetY[i] * directionY);
                return support;
            }

            internal static double GetClosestPoint(double[] polygon, double x, double y, out double closestX, out double closestY)
            {
                int count = polygon.Length / 2;
                double bestDistance = double.MaxValue;
                closestX = polygon[0];
                closestY = polygon[1];
                for (int i = 0; i < count; i++)
                {
                    int j = (i + 1) % count;
                    double ax = polygon[i * 2], ay = polygon[i * 2 + 1];
                    double dx = polygon[j * 2] - ax, dy = polygon[j * 2 + 1] - ay;
                    double lengthSquared = dx * dx + dy * dy;
                    double t = lengthSquared > 0.0 ? ((x - ax) * dx + (y - ay) * dy) / lengthSquared : 0.0;
                    t = Math.Max(0.0, Math.Min(1.0, t));
                    double px = ax + t * dx, py = ay + t * dy;
                    double distance = Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        closestX = px;
                        closestY = py;
                    }
                }
                return bestDistance;
            }

            private static bool IsInside(double[] polygon, double x, double y)
            {
                bool inside = false;
                int count = polygon.Length / 2;
                for (int i = 0, j = count - 1; i < count; j = i++)
                {
                    double xi = polygon[i * 2], yi = polygon[i * 2 + 1];
                    double xj = polygon[j * 2], yj = polygon[j * 2 + 1];
                    if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi)
                        inside = !inside;
                }
                return inside;
            }
        }
    }
}
