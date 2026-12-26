using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;

namespace AutoRoids.AI
{
    internal enum AiTargetKind { SmallUfo, LargeUfo, SmallAsteroid, MediumAsteroid, LargeAsteroid, EnemyBullet }

    internal struct AiBody
    {
        public object Id;
        public AiTargetKind Kind;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Radius;
        public float Score;
        public float RemainingFrames;
    }

    internal sealed class AiFrame
    {
        public Vector2 Min, Max, ShipPosition, ShipVelocity;
        public float ShipRadius, ShipHeadingDegrees, RotationDegreesPerFrame, Acceleration, MaxSpeed;
        public float BulletSpeed, BulletLifetime, BulletMuzzleOffset;
        public bool HyperspaceAvailable;
        public int HyperspaceCooldownMilliseconds;
        public readonly List<AiBody> Bodies = new List<AiBody>();
        public readonly List<AiBody> PlayerShots = new List<AiBody>();
    }

    internal sealed class AiConfiguration
    {
        public float SmallUfoPriority = 100f, LargeUfoPriority = 80f;
        public float SmallAsteroidPriority = 60f, MediumAsteroidPriority = 45f, LargeAsteroidPriority = 30f;
        public float DistancePenalty = 0.02f, ObstructionPenalty = 40f, NoInterceptPenalty = 35f;
        public float TargetSwitchMargin = 12f;
        public float TargetScoreWeight = 0.01f, InterceptTimePenalty = 0.3f, TargetSpeedPenalty = 0.2f, TargetThreatBonus = 15f;
        public float AimToleranceDegrees = 5f, SteeringToleranceDegrees = 2f, SteeringHysteresisDegrees = 1f, ThrustAngleDegrees = 30f;
        public float CruiseSpeedFraction = 0.65f, RepositionVelocityAngleDegrees = 30f;
        public bool PreferScreenCenter = false, FastCenterReturn = false;
        public bool ConserveAmmo = false;
        public bool PrioritizeSmallRocks = false;
        public float SmallRockBonus = 30f, MediumRockBonus = 15f;
        public float AmmoHitRadiusFraction = 0.5f;
        public float CenterOuterRadiusFraction = 0.22f, CenterInnerRadiusFraction = 0.10f;
        public float CenterSpeedFraction = 0.4f, CenterVelocityTolerance = 0.5f;
        public float DangerHorizonFrames = 45f, DangerDistance = 70f, CollisionMargin = 4f;
        public float EvadeThreshold = 0.32f, EvadeExitThreshold = 0.18f, EmergencyThreshold = 0.9f;
        public float AggregateThreatWeight = 0.35f, ConvergingThreatThreshold = 0.2f, RecedingThreatWeight = 0.15f;
        public float ImminentCollisionFrames = 10f, MultiThreatCollisionFrames = 20f;
        public int MultiThreatCount = 2, RepositionMinFrames = 20;
        public float EscapeSwitchMargin = 0.05f;
        public int EscapeDirections = 12, EscapeSimulationFrames = 45, EscapeSampleStep = 3;
        public float EscapeTurnPenalty = 0.04f, EscapeMomentumPenalty = 0.05f;
        public float ShieldCollisionFrames = 8f;
        public int ShieldReleaseFrames = 3, ShieldBeforeHyperspaceFrames = 90, HyperspaceThreatCount = 3;
        public int HyperspaceCooldownFrames = 180;
        public bool EnableShield = true, EnableHyperspace = true, EnableDiagnostics = false;
        public bool EnableEscapeAlternatives = false, EnableTargetRankings = false;

        internal void GetCenterRadii(Vector2 size, out float inner, out float outer)
        {
            float extent = Math.Min(size.X, size.Y);
            float fraction = float.IsFinite(CenterOuterRadiusFraction) ? CenterOuterRadiusFraction : 0f;
            outer = extent * Math.Clamp(fraction, 0.01f, 0.49f);
            fraction = float.IsFinite(CenterInnerRadiusFraction) ? CenterInnerRadiusFraction : 0f;
            inner = Math.Min(outer * 0.9f, extent * Math.Clamp(fraction, 0f, 1f));
        }
    }

    internal enum AiState { Search, AttackUfo, AttackAsteroid, Evade, Escape, Reposition, Hyperspace }

    internal struct AiThreatDiagnostic
    {
        public Vector2 CollisionPoint;
        public float Score, TimeToClosest;
    }

    internal struct AiBodyDiagnostic
    {
        public AiBody Body;
        public float Risk, PredictionFrames;
    }

    internal struct AiTargetDiagnostic
    {
        public AiBody Body;
        public float Priority;
    }

    internal sealed class AiEscapeDiagnostic
    {
        public readonly List<Vector2> Path = new List<Vector2>();
        public float Risk, FirstCollision;
    }

    internal sealed class AiDiagnostics
    {
        public readonly List<AiEscapeDiagnostic> EscapeAlternatives = new List<AiEscapeDiagnostic>();
        public int EscapeAlternativeCount { get; internal set; }
        public int SelectedEscapeIndex { get; internal set; } = -1;
        public readonly List<AiTargetDiagnostic> TargetRankings = new List<AiTargetDiagnostic>();
        public object SelectedTargetId { get; internal set; }
        public bool CenterReturnActive { get; internal set; }
        public int HyperspaceCooldownFrames { get; internal set; }
        public readonly List<AiBodyDiagnostic> NearbyBodies = new List<AiBodyDiagnostic>();
        public AiState State { get; internal set; }
        public AiTargetKind? TargetKind { get; internal set; }
        public float TargetPriority { get; internal set; }
        public float DesiredHeadingDegrees { get; internal set; }
        public Vector2? InterceptionPoint { get; internal set; }
        public Vector2? TargetPosition { get; internal set; }
        public Vector2 ShipPosition { get; internal set; }
        public Vector2 BorderMin { get; internal set; }
        public Vector2 BorderMax { get; internal set; }
        public Vector2? FiringPosition { get; internal set; }
        public Vector2? AimVector { get; internal set; }
        public Vector2? TargetDisplacement { get; internal set; }
        public float? EscapeHeadingDegrees { get; internal set; }
        public bool ShieldActive { get; internal set; }
        public readonly List<Vector2> EscapePath = new List<Vector2>();
        public readonly List<AiThreatDiagnostic> Threats = new List<AiThreatDiagnostic>();
    }

    internal sealed class AiDecision
    {
        public bool Left, Right, Thrust, Fire, Hyperspace, Shield;
    }

    internal sealed class AsteroidsAI
    {
        private const float Epsilon = 0.0001f;
        private const double CenterHoldSeconds = 0.5;
        private readonly AiConfiguration config;
        private readonly AiDecision decision = new AiDecision();
        private readonly AiDiagnostics diagnostics = new AiDiagnostics();
        private readonly Stopwatch centerHoldClock = new Stopwatch();
        private object targetId;
        private AiTargetKind lastTargetKind;
        private float lastTargetScore;
        private AiState state;
        private int hyperspaceCooldown, steeringDirection, repositionFrames;
        private int shieldFrames, shieldReleaseFrames;
        private float escapeHeading, repositionHeading;
        private bool hasEscapeHeading, escapeThrust;
        private bool returningToCenter, ufoWasPresent;
        private object observedUfoId;
        private readonly List<int> nearbyThreats = new List<int>();
        private readonly List<Vector2> candidatePath = new List<Vector2>();

        private struct DangerAssessment
        {
            public float Score, FirstCollision;
            public int Converging;
            public bool Overlap;
        }

        private struct EscapeChoice
        {
            public float Heading, Cost, FirstCollision;
            public bool Thrust;
        }

        public AsteroidsAI(AiConfiguration configuration = null)
        {
            config = configuration ?? new AiConfiguration();
        }

        public AiDiagnostics Diagnostics { get { return diagnostics; } }
        public bool DebugEnabled { get { return config.EnableDiagnostics; } set { config.EnableDiagnostics = value; } }

        public void Reset()
        {
            targetId = null;
            state = AiState.Search;
            hyperspaceCooldown = 0; steeringDirection = 0; repositionFrames = 0;
            shieldFrames = 0; shieldReleaseFrames = 0;
            returningToCenter = false;
            centerHoldClock.Reset();
            ufoWasPresent = false;
            observedUfoId = null;
            hasEscapeHeading = false; escapeHeading = 0f; escapeThrust = false;
            nearbyThreats.Clear();
            ClearDecision();
            ClearDiagnostics();
        }

        public void Pause()
        {
            centerHoldClock.Stop();
        }

        public void AfterHyperspace()
        {
            int cooldown = hyperspaceCooldown;
            bool pendingCenterReturn = returningToCenter, hadUfo = ufoWasPresent;
            object ufoId = observedUfoId;
            Reset();
            hyperspaceCooldown = cooldown;
            returningToCenter = pendingCenterReturn;
            ufoWasPresent = hadUfo;
            observedUfoId = ufoId;
            state = AiState.Hyperspace;
            diagnostics.State = state;
        }

        public AiDecision Update(AiFrame frame)
        {
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            ClearDecision();
            ClearDiagnostics();
            if (hyperspaceCooldown > 0) hyperspaceCooldown--;
            if (state == AiState.Hyperspace) { state = AiState.Search; targetId = null; }

            Vector2 min = SafeVector(frame.Min), max = SafeVector(frame.Max);
            Vector2 size = new Vector2(Extent(min.X, max.X), Extent(min.Y, max.Y));
            Vector2 ship = Wrap(SafeVector(frame.ShipPosition), min, size);
            Vector2 velocity = SafeVector(frame.ShipVelocity);
            diagnostics.ShipPosition = ship;
            diagnostics.BorderMin = min;
            diagnostics.BorderMax = max;
            diagnostics.HyperspaceCooldownFrames = hyperspaceCooldown;
            UpdateCenterRequest(frame, ship, min, size);
            // Firing occurs after ship movement; bullets do not inherit ship velocity.
            Vector2 firingPosition = Wrap(ship + velocity, min, size);
            AiBody selected = default(AiBody);
            Vector2 intercept = Vector2.Zero, selectedDirection = Vector2.Zero;
            float selectedScore = float.NegativeInfinity, selectedTime = 0f;
            bool selectedIntercept = false, selectedBlocked = false, found = false;
            if (config.EnableTargetRankings)
                found = SelectTarget(frame, firingPosition, min, size, out selected, out selectedScore,
                    out intercept, out selectedDirection, out selectedTime, out selectedIntercept, out selectedBlocked, true);
            float heading = NormalizeAngle(Safe(frame.ShipHeadingDegrees));
            float radius = NonNegative(frame.ShipRadius);
            DangerAssessment danger = AssessDanger(frame, ship, velocity, min, size, radius, config.EnableDiagnostics);
            bool shieldAvailable = config.EnableShield && frame.HyperspaceAvailable;
            bool shieldNeeded = shieldAvailable && (danger.Overlap || danger.FirstCollision <= NonNegative(config.ShieldCollisionFrames));
            if (shieldNeeded)
                shieldReleaseFrames = Math.Max(0, config.ShieldReleaseFrames);
            else if (!shieldAvailable)
                shieldReleaseFrames = 0;
            decision.Shield = shieldNeeded || shieldReleaseFrames > 0;
            if (!shieldNeeded && shieldReleaseFrames > 0)
                shieldReleaseFrames--;
            shieldFrames = decision.Shield ? Math.Min(shieldFrames + 1, int.MaxValue - 1) : 0;
            diagnostics.ShieldActive = decision.Shield;
            bool wasEvading = state == AiState.Evade || state == AiState.Escape;
            float threshold = wasEvading ? Unit(config.EvadeExitThreshold) : Unit(config.EvadeThreshold);
            float emergencyWindow = Math.Max(NonNegative(config.ImminentCollisionFrames), NonNegative(config.MultiThreatCollisionFrames));
            bool collisionSoon = danger.Overlap || danger.FirstCollision <= emergencyWindow;
            if ((danger.Score > 0f && (danger.Score >= threshold || collisionSoon)) || decision.Shield)
            {
                EscapeChoice escape = ChooseEscape(frame, ship, velocity, heading, min, size, radius);
                bool noImmediateEscape = escape.FirstCollision <= NonNegative(config.ImminentCollisionFrames);
                bool trappedByMultiple = danger.Converging >= Math.Max(2, config.MultiThreatCount)
                    && escape.FirstCollision <= NonNegative(config.MultiThreatCollisionFrames);
                bool emergency = danger.Overlap || noImmediateEscape || trappedByMultiple;
                bool shieldTooLong = shieldFrames >= Math.Max(1, config.ShieldBeforeHyperspaceFrames);
                bool severeTrap = danger.Converging >= Math.Max(2, config.HyperspaceThreatCount) && noImmediateEscape;
                bool preferHyperspace = !shieldAvailable || shieldTooLong || severeTrap;
                if (emergency && preferHyperspace && config.EnableHyperspace && frame.HyperspaceAvailable && hyperspaceCooldown == 0)
                {
                    decision.Hyperspace = true;
                    decision.Shield = false;
                    diagnostics.ShieldActive = false;
                    state = AiState.Hyperspace;
                    targetId = null;
                    hasEscapeHeading = false;
                    hyperspaceCooldown = Math.Max(1, config.HyperspaceCooldownFrames);
                    diagnostics.HyperspaceCooldownFrames = hyperspaceCooldown;
                    diagnostics.State = state;
                    diagnostics.DesiredHeadingDegrees = heading;
                    return decision;
                }
                state = emergency || danger.Score >= Unit(config.EmergencyThreshold)
                    || (state == AiState.Escape && danger.Score >= Unit(config.EvadeExitThreshold)) ? AiState.Escape : AiState.Evade;
                escapeHeading = escape.Heading; escapeThrust = escape.Thrust; hasEscapeHeading = true;
                Steer(heading, escape.Heading, frame.RotationDegreesPerFrame);
                decision.Thrust = escape.Thrust && Math.Abs(AngleDelta(heading, escape.Heading)) <= Clamp(NonNegative(config.ThrustAngleDegrees), 0f, 180f);
                diagnostics.State = state;
                diagnostics.DesiredHeadingDegrees = escape.Heading;
                if (config.EnableDiagnostics) diagnostics.EscapeHeadingDegrees = escape.Heading;
                PopulateRetainedTarget(frame);
                return decision;
            }
            hasEscapeHeading = false;
            if (TryReturnToCenter(frame, ship, velocity, heading, min, size))
            {
                PopulateRetainedTarget(frame);
                return decision;
            }
            if (!config.EnableTargetRankings)
                found = SelectTarget(frame, firingPosition, min, size, out selected, out selectedScore,
                    out intercept, out selectedDirection, out selectedTime, out selectedIntercept, out selectedBlocked);
            if (!found)
            {
                targetId = null;
                state = AiState.Search;
                steeringDirection = 0;
                decision.Thrust = ShouldCruise(frame, velocity);
                diagnostics.State = state;
                diagnostics.DesiredHeadingDegrees = heading;
                return decision;
            }

            bool sameTarget = targetId != null && ReferenceEquals(targetId, selected.Id);
            targetId = selected.Id;
            diagnostics.SelectedTargetId = targetId;
            lastTargetKind = selected.Kind; lastTargetScore = selectedScore;
            diagnostics.TargetKind = selected.Kind;
            diagnostics.TargetPriority = selectedScore;
            diagnostics.TargetPosition = SafeVector(selected.Position);
            float desired = selectedDirection.LengthSquared() > Epsilon ? DirectionAngle(selectedDirection) : heading;
            if (!selectedIntercept || selectedBlocked || (state == AiState.Reposition && sameTarget && repositionFrames > 0))
            {
                if (state != AiState.Reposition || !sameTarget || repositionFrames <= 0)
                {
                    repositionHeading = NormalizeAngle(desired + 90f);
                    repositionFrames = Math.Max(1, config.RepositionMinFrames);
                }
                state = AiState.Reposition;
                repositionFrames--;
                desired = repositionHeading;
                Steer(heading, desired, frame.RotationDegreesPerFrame);
                bool changeVelocity = SafeLength(velocity) > Epsilon &&
                    Math.Abs(AngleDelta(DirectionAngle(velocity), desired)) > Clamp(NonNegative(config.RepositionVelocityAngleDegrees), 0f, 180f);
                decision.Thrust = (ShouldCruise(frame, velocity) || changeVelocity) &&
                    Math.Abs(AngleDelta(heading, desired)) <= Clamp(NonNegative(config.ThrustAngleDegrees), 0f, 180f);
            }
            else
            {
                state = IsUfo(selected.Kind) ? AiState.AttackUfo : AiState.AttackAsteroid;
                Steer(heading, desired, frame.RotationDegreesPerFrame);
                float error = Math.Abs(AngleDelta(heading, desired));
                decision.Fire = error <= Clamp(NonNegative(config.AimToleranceDegrees), 0f, 180f);
                decision.Thrust = ShouldCruise(frame, velocity) && error <= Clamp(NonNegative(config.ThrustAngleDegrees), 0f, 180f);
                if (config.ConserveAmmo && decision.Fire)
                    decision.Fire = !decision.Shield && !HasIncomingShot(frame, selected, min, size) &&
                        PredictShotHit(frame, selected, ship, velocity, heading, min, size);
                if (config.EnableDiagnostics)
                {
                    diagnostics.InterceptionPoint = intercept;
                    diagnostics.FiringPosition = firingPosition;
                    diagnostics.AimVector = selectedDirection;
                    diagnostics.TargetDisplacement = SafeVector(SafeVector(selected.Velocity) * selectedTime);
                }
            }
            diagnostics.State = state;
            diagnostics.DesiredHeadingDegrees = desired;
            return decision;
        }

        private bool ShouldCruise(AiFrame frame, Vector2 velocity)
        {
            float maxSpeed = NonNegative(frame.MaxSpeed);
            return !returningToCenter && maxSpeed > Epsilon && SafeLength(velocity) < maxSpeed * Unit(config.CruiseSpeedFraction);
        }

        private void UpdateCenterRequest(AiFrame frame, Vector2 ship, Vector2 min, Vector2 size)
        {
            bool ufoPresent = false;
            object ufoId = null;
            foreach (AiBody body in frame.Bodies)
            {
                if (!IsUfo(body.Kind) || Lifetime(body) <= 0f) continue;
                if (size.X > 0f && (body.Position.X < min.X || body.Position.X >= min.X + size.X)) continue;
                ufoPresent = true;
                ufoId = body.Id;
                break;
            }
            bool appeared = ufoPresent && (!ufoWasPresent || !ReferenceEquals(observedUfoId, ufoId));
            ufoWasPresent = ufoPresent;
            observedUfoId = ufoId;
            if (!config.PreferScreenCenter)
            {
                returningToCenter = false;
                centerHoldClock.Reset();
                return;
            }
            if (appeared)
            {
                returningToCenter = true;
                centerHoldClock.Reset();
            }
            if (returningToCenter && size.X > 0f && size.Y > 0f)
            {
                config.GetCenterRadii(size, out float inner, out _);
                if (SafeLength(min + size * 0.5f - ship) <= inner)
                {
                    centerHoldClock.Start();
                    if (centerHoldClock.Elapsed.TotalSeconds >= CenterHoldSeconds)
                    {
                        returningToCenter = false;
                        centerHoldClock.Reset();
                    }
                }
                else
                    centerHoldClock.Reset();
            }
            else
                centerHoldClock.Reset();
        }

        private bool TryReturnToCenter(AiFrame frame, Vector2 ship, Vector2 velocity, float heading, Vector2 min, Vector2 size)
        {
            if (!returningToCenter || size.X <= 0f || size.Y <= 0f)
                return false;

            Vector2 toCenter = min + size * 0.5f - ship;
            float distance = SafeLength(toCenter);
            config.GetCenterRadii(size, out float inner, out _);
            float acceleration = NonNegative(frame.Acceleration);
            float tolerance = Math.Max(Epsilon, Math.Min(NonNegative(config.CenterVelocityTolerance), acceleration * 0.5f));
            if (acceleration <= Epsilon || frame.MaxSpeed <= Epsilon)
                return false;

            float maxSpeed = NonNegative(frame.MaxSpeed) * (config.FastCenterReturn ? 1f : Unit(config.CenterSpeedFraction));
            // Reserve enough distance to turn around before braking to a stop.
            float turnFrames = 180f / Math.Max(NonNegative(frame.RotationDegreesPerFrame), Epsilon);
            float turnSpeed = acceleration * turnFrames;
            float remaining = Math.Max(0f, distance - inner * 0.35f);
            float desiredSpeed = Math.Min(maxSpeed, (float)Math.Sqrt((double)turnSpeed * turnSpeed + 2.0 * acceleration * remaining) - turnSpeed);
            Vector2 desiredVelocity = distance > Epsilon ? toCenter * (desiredSpeed / distance) : Vector2.Zero;
            Vector2 correction = desiredVelocity - velocity;
            float desiredHeading = SafeLength(correction) > tolerance ? DirectionAngle(correction) : heading;
            Steer(heading, desiredHeading, frame.RotationDegreesPerFrame);
            decision.Thrust = SafeLength(correction) > tolerance &&
                Math.Abs(AngleDelta(heading, desiredHeading)) <= Clamp(NonNegative(config.ThrustAngleDegrees), 0f, 180f);
            state = AiState.Reposition;
            diagnostics.CenterReturnActive = true;
            diagnostics.State = state;
            diagnostics.DesiredHeadingDegrees = desiredHeading;
            return true;
        }

        private void PopulateRetainedTarget(AiFrame frame)
        {
            if (targetId == null) return;
            for (int i = 0; i < frame.Bodies.Count; i++)
                if (ReferenceEquals(targetId, frame.Bodies[i].Id))
                {
                    diagnostics.SelectedTargetId = targetId;
                    diagnostics.TargetKind = lastTargetKind;
                    diagnostics.TargetPriority = lastTargetScore;
                    diagnostics.TargetPosition = SafeVector(frame.Bodies[i].Position);
                    return;
                }
            targetId = null;
        }

        private bool SelectTarget(AiFrame frame, Vector2 ship, Vector2 min, Vector2 size,
            out AiBody selected, out float score, out Vector2 point, out Vector2 direction,
            out float interceptTime, out bool canIntercept, out bool blocked, bool record = false)
        {
            selected = default(AiBody); score = float.NegativeInfinity; point = direction = Vector2.Zero;
            interceptTime = 0f; canIntercept = blocked = false;
            AiBody retained = default(AiBody); Vector2 retainedPoint = Vector2.Zero, retainedDirection = Vector2.Zero;
            float retainedScore = float.NegativeInfinity, retainedTime = 0f; bool retainedIntercept = false, retainedBlocked = false;
            int count = 0;
            for (int i = 0; i < frame.Bodies.Count; i++)
            {
                AiBody body = frame.Bodies[i];
                if (body.Kind == AiTargetKind.EnemyBullet || !IsTarget(body.Kind)) continue;
                count++;
                Vector2 target = WrapBody(SafeVector(body.Position), min, size, body.Kind);
                Vector2 relative = Relative(ship, target, size, AiTargetKind.SmallAsteroid);
                Vector2 aim, hit;
                float time;
                bool hitPossible = Intercept(frame, ship, body, min, size, out aim, out hit, out time);
                if (!hitPossible) { aim = relative; hit = target; }
                Vector2 relativeVelocity = SafeVector(body.Velocity) - SafeVector(frame.ShipVelocity);
                float horizon = NonNegative(config.DangerHorizonFrames);
                float closest = ClosestTime(relative, relativeVelocity, horizon);
                float combined = NonNegative(frame.ShipRadius) + NonNegative(body.Radius) + NonNegative(config.CollisionMargin);
                float targetThreat = DangerScore(SafeLength(relative + relativeVelocity * closest), combined, closest, horizon);
                float priority = Priority(body.Kind) + Safe(body.Score) * Safe(config.TargetScoreWeight)
                    - NonNegative(config.DistancePenalty) * SafeLength(relative)
                    - NonNegative(config.TargetSpeedPenalty) * SafeLength(SafeVector(body.Velocity))
                    - (hitPossible ? NonNegative(config.InterceptTimePenalty) * time : NonNegative(config.NoInterceptPenalty))
                    + NonNegative(config.TargetThreatBonus) * targetThreat
                    + SmallRockBonus(body.Kind);
                priority = Safe(priority);
                bool retainedCandidate = targetId != null && ReferenceEquals(body.Id, targetId);
                bool obstructed = hitPossible && (record || priority > score || retainedCandidate) && IsObstructed(frame, i, ship, aim, time, min, size);
                if (obstructed) priority = Safe(priority - NonNegative(config.ObstructionPenalty));
                if (record) diagnostics.TargetRankings.Add(new AiTargetDiagnostic { Body = body, Priority = priority });
                if (priority > score)
                {
                    selected = body; score = priority; point = hit; direction = aim; interceptTime = time;
                    canIntercept = hitPossible; blocked = obstructed;
                }
                if (retainedCandidate)
                {
                    retained = body; retainedScore = priority; retainedPoint = hit; retainedDirection = aim; retainedTime = time;
                    retainedIntercept = hitPossible; retainedBlocked = obstructed;
                }
            }
            if (record) diagnostics.TargetRankings.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            if (count == 0) return false;
            if (retainedScore > float.NegativeInfinity && retainedScore + NonNegative(config.TargetSwitchMargin) >= score)
            {
                selected = retained; score = retainedScore; point = retainedPoint; direction = retainedDirection; interceptTime = retainedTime;
                canIntercept = retainedIntercept; blocked = retainedBlocked;
            }
            return true;
        }

        private bool Intercept(AiFrame frame, Vector2 ship, AiBody body, Vector2 min, Vector2 size,
            out Vector2 direction, out Vector2 point, out float time)
        {
            direction = point = Vector2.Zero; time = 0f;
            double speed = NonNegative(frame.BulletSpeed), life = NonNegative(frame.BulletLifetime);
            double muzzle = NonNegative(frame.BulletMuzzleOffset);
            if (speed <= Epsilon || life <= 0) return false;
            Vector2 target = WrapBody(SafeVector(body.Position), min, size, body.Kind);
            Vector2 v = SafeVector(body.Velocity);
            double best = double.PositiveInfinity, bestX = 0, bestY = 0;
            int xStart = size.X <= 0 ? 0 : -1;
            int xEnd = size.X <= 0 ? 0 : 1;
            int yStart = size.Y <= 0 ? 0 : -1, yEnd = size.Y <= 0 ? 0 : 1;
            for (int x = xStart; x <= xEnd; x++)
                for (int y = yStart; y <= yEnd; y++)
                {
                    double rx = (double)target.X - ship.X + x * (double)size.X;
                    double ry = (double)target.Y - ship.Y + y * (double)size.Y;
                    double a = (double)v.X * v.X + (double)v.Y * v.Y - speed * speed;
                    double b = 2 * (rx * v.X + ry * v.Y - muzzle * speed);
                    double c = rx * rx + ry * ry - muzzle * muzzle;
                    double t = FirstRoot(a, b, c);
                    if (t < 0 || t > life || t >= best) continue;
                    double hx = rx + v.X * t, hy = ry + v.Y * t;
                    // A UFO exits through a horizontal edge instead of wrapping.
                    double worldX = target.X + v.X * t;
                    if (IsUfo(body.Kind) && size.X > 0 && (worldX < min.X || worldX >= (double)min.X + size.X)) continue;
                    best = t; bestX = hx; bestY = hy;
                }
            if (double.IsInfinity(best)) return false;
            direction = SafeVector(new Vector2((float)bestX, (float)bestY));
            if (direction.LengthSquared() <= Epsilon) return false;
            point = IsUfo(body.Kind)
                ? new Vector2((float)(target.X + v.X * best), WrapAxis((float)(target.Y + v.Y * best), min.Y, size.Y))
                : Wrap(ship + direction, min, size);
            time = (float)best;
            return true;
        }

        private bool PredictShotHit(AiFrame frame, AiBody target, Vector2 ship, Vector2 velocity, float heading, Vector2 min, Vector2 size)
        {
            float shotHeading = heading + (decision.Left ? 1f : decision.Right ? -1f : 0f) * NonNegative(frame.RotationDegreesPerFrame);
            Vector2 direction = UnitVector(shotHeading);
            Vector2 movement = velocity;
            if (decision.Thrust)
            {
                movement += direction * NonNegative(frame.Acceleration);
                float speed = SafeLength(movement), limit = Math.Max(SafeLength(velocity), NonNegative(frame.MaxSpeed));
                if (limit > Epsilon && speed > limit) movement *= limit / speed;
            }
            Vector2 origin = Wrap(ship + movement, min, size);
            Vector2 muzzle = origin + direction * NonNegative(frame.BulletMuzzleOffset);
            return ShotHasSolution(frame, target, muzzle, direction, min, size);
        }

        internal bool CanFireAt(AiFrame frame, Vector2 muzzle, float heading)
        {
            if (!config.ConserveAmmo) return true;
            if (!decision.Fire || decision.Shield || targetId == null) return false;
            Vector2 min = SafeVector(frame.Min), max = SafeVector(frame.Max);
            Vector2 size = new Vector2(Extent(min.X, max.X), Extent(min.Y, max.Y));
            foreach (AiBody body in frame.Bodies)
                if (ReferenceEquals(body.Id, targetId))
                    return !HasIncomingShot(frame, body, min, size) &&
                        ShotHasSolution(frame, body, muzzle, UnitVector(heading), min, size);
            return false;
        }

        private bool HasIncomingShot(AiFrame frame, AiBody target, Vector2 min, Vector2 size)
        {
            foreach (AiBody shot in frame.PlayerShots)
            {
                float speed = SafeLength(shot.Velocity);
                if (speed <= Epsilon || Lifetime(shot) <= 0f) continue;
                if (float.IsFinite(ShotHitTime(target, shot.Position, shot.Velocity, Lifetime(shot), min, size)))
                    return true;
            }
            return false;
        }

        private bool ShotHasSolution(AiFrame frame, AiBody target, Vector2 muzzle, Vector2 direction, Vector2 min, Vector2 size)
        {
            float speed = NonNegative(frame.BulletSpeed);
            if (speed <= Epsilon) return false;
            float hitTime = ShotHitTime(target, muzzle, direction * speed, NonNegative(frame.BulletLifetime), min, size);
            if (!float.IsFinite(hitTime)) return false;
            int targetIndex = -1;
            for (int i = 0; i < frame.Bodies.Count; i++)
                if (ReferenceEquals(frame.Bodies[i].Id, target.Id)) { targetIndex = i; break; }
            Vector2 origin = muzzle - direction * NonNegative(frame.BulletMuzzleOffset);
            return !IsObstructed(frame, targetIndex, origin,
                direction * (NonNegative(frame.BulletMuzzleOffset) + speed * hitTime), hitTime, min, size);
        }

        private float ShotHitTime(AiBody target, Vector2 muzzle, Vector2 shotVelocity, float lifetime, Vector2 min, Vector2 size)
        {
            float duration = Math.Min(lifetime, Lifetime(target));
            Vector2 position = WrapBody(SafeVector(target.Position), min, size, target.Kind);
            Vector2 targetVelocity = SafeVector(target.Velocity);
            if (IsUfo(target.Kind) && size.X > 0f)
            {
                if (position.X < min.X || position.X >= min.X + size.X) return float.PositiveInfinity;
                if (targetVelocity.X > 0f) duration = Math.Min(duration, (min.X + size.X - position.X) / targetVelocity.X);
                else if (targetVelocity.X < 0f) duration = Math.Min(duration, (min.X - position.X) / targetVelocity.X);
            }
            if (duration <= 0f) return float.PositiveInfinity;
            Vector2 relative = Relative(muzzle, position, size, target.Kind);
            Vector2 relativeVelocity = targetVelocity - shotVelocity;
            float radius = NonNegative(target.Radius) * Unit(config.AmmoHitRadiusFraction);
            float hitTime = float.PositiveInfinity;
            int xs = size.X > 0f ? 1 : 0, ys = size.Y > 0f ? 1 : 0;
            for (int x = -xs; x <= xs; x++)
                for (int y = -ys; y <= ys; y++)
                    hitTime = Math.Min(hitTime, CollisionTime(relative + new Vector2(x * size.X, y * size.Y), relativeVelocity, radius, duration));
            return hitTime;
        }

        private bool IsObstructed(AiFrame frame, int targetIndex, Vector2 ship, Vector2 aim, float time, Vector2 min, Vector2 size)
        {
            float length = SafeLength(aim);
            if (length <= Epsilon || time <= Epsilon) return false;
            Vector2 unit = aim / length;
            Vector2 start = ship + unit * NonNegative(frame.BulletMuzzleOffset);
            Vector2 shotVelocity = unit * NonNegative(frame.BulletSpeed);
            for (int i = 0; i < frame.Bodies.Count; i++)
            {
                if (i == targetIndex) continue;
                AiBody obstacle = frame.Bodies[i];
                if (obstacle.Kind == AiTargetKind.EnemyBullet) continue;
                Vector2 obstaclePosition = WrapBody(SafeVector(obstacle.Position), min, size, obstacle.Kind);
                Vector2 relative = Relative(start, obstaclePosition, size, obstacle.Kind);
                Vector2 obstacleVelocity = SafeVector(obstacle.Velocity);
                Vector2 rv = obstacleVelocity - shotVelocity;
                float duration = Math.Min(time, Lifetime(obstacle));
                if (IsUfo(obstacle.Kind) && size.X > 0f)
                {
                    if (obstaclePosition.X < min.X || obstaclePosition.X >= (double)min.X + size.X) continue;
                    if (obstacleVelocity.X > 0f) duration = Math.Min(duration, (min.X + size.X - obstaclePosition.X) / obstacleVelocity.X);
                    else if (obstacleVelocity.X < 0f) duration = Math.Min(duration, (min.X - obstaclePosition.X) / obstacleVelocity.X);
                }
                if (duration <= 0) continue;
                float radius = NonNegative(obstacle.Radius);
                int xs = size.X <= 0f ? 0 : 1;
                int ys = size.Y <= 0f ? 0 : 1;
                for (int x = -xs; x <= xs; x++)
                    for (int y = -ys; y <= ys; y++)
                    {
                        Vector2 image = relative + new Vector2(x * size.X, y * size.Y);
                        if (SafeLength(image) > SafeLength(rv) * duration + radius) continue;
                        float t = ClosestTime(image, rv, duration);
                        if (SafeLength(image + rv * t) <= radius) return true;
                    }
            }
            return false;
        }

        private DangerAssessment AssessDanger(AiFrame frame, Vector2 ship, Vector2 velocity, Vector2 min, Vector2 size, float shipRadius, bool record)
        {
            DangerAssessment result = new DangerAssessment { FirstCollision = float.PositiveInfinity };
            float safetyWindow = Math.Min(240f, Math.Max(NonNegative(config.ImminentCollisionFrames), NonNegative(config.MultiThreatCollisionFrames)));
            float shieldWindow = config.EnableShield ? NonNegative(config.ShieldCollisionFrames) : 0f;
            float horizon = Math.Max(1f, Math.Max(Math.Max(NonNegative(config.DangerHorizonFrames), safetyWindow), shieldWindow));
            float broadHorizon = Math.Max(horizon, Math.Max(1, Math.Min(240, config.EscapeSimulationFrames)));
            float shipSpeed = SafeLength(velocity);
            double shipReach = (double)shipSpeed * broadHorizon
                + (double)NonNegative(frame.Acceleration) * broadHorizon * (broadHorizon + 1) / 2;
            float maxSpeed = NonNegative(frame.MaxSpeed);
            if (maxSpeed > Epsilon) shipReach = Math.Min(shipReach, (double)Math.Max(maxSpeed, shipSpeed) * broadHorizon);
            float convergingTotal = 0f, worst = 0f;
            bool worstConverging = false;
            nearbyThreats.Clear();
            for (int i = 0; i < frame.Bodies.Count; i++)
            {
                AiBody body = frame.Bodies[i];
                float life = Lifetime(body);
                if (life <= 0f) continue;
                Vector2 start = WrapBody(SafeVector(body.Position), min, size, body.Kind);
                Vector2 bodyVelocity = SafeVector(body.Velocity);
                if (IsUfo(body.Kind) && size.X > 0f && (start.X < min.X || start.X >= (double)min.X + size.X)) continue;
                Vector2 relative = Relative(ship, start, size, body.Kind);
                float physicalRadius = shipRadius + NonNegative(body.Radius);
                float combined = physicalRadius + NonNegative(config.CollisionMargin);
                double reach = shipReach + (double)SafeLength(bodyVelocity) * Math.Min(broadHorizon, life)
                    + combined + NonNegative(config.DangerDistance);
                Vector2 broadRelative = Relative(ship, start, size, AiTargetKind.SmallAsteroid);
                if (SafeLength(broadRelative) > reach) continue;
                nearbyThreats.Add(i);
                float duration = Math.Min(horizon, life);
                if (IsUfo(body.Kind) && size.X > 0f)
                {
                    if (bodyVelocity.X > 0f) duration = Math.Min(duration, (min.X + size.X - start.X) / bodyVelocity.X);
                    else if (bodyVelocity.X < 0f) duration = Math.Min(duration, (min.X - start.X) / bodyVelocity.X);
                }
                if (duration <= 0f) continue;
                Vector2 rv = bodyVelocity - velocity;
                float score = 0f, t = 0f;
                bool converging = false;
                int xs = size.X <= 0f ? 0 : 1;
                int ys = size.Y <= 0f ? 0 : 1;
                for (int x = -xs; x <= xs; x++)
                    for (int y = -ys; y <= ys; y++)
                    {
                        Vector2 image = relative + new Vector2(x * size.X, y * size.Y);
                        float candidateTime = ClosestTime(image, rv, duration);
                        float distance = SafeLength(image + rv * candidateTime);
                        float candidateScore = Math.Max(DangerScore(SafeLength(image), combined, 0f, horizon),
                            DangerScore(distance, combined, candidateTime, horizon));
                        float entry = CollisionTime(image, rv, physicalRadius, duration);
                        if (entry == 0f) result.Overlap = true;
                        if (entry < result.FirstCollision) result.FirstCollision = entry;
                        if (entry < float.PositiveInfinity)
                            candidateScore = Math.Max(candidateScore, DangerScore(combined, combined, entry, horizon));
                        else if (candidateTime == 0f && Vector2.Dot(image, rv) > 0f)
                            candidateScore *= Unit(config.RecedingThreatWeight);
                        if (candidateScore > score) { score = candidateScore; t = candidateTime; }
                        if (candidateTime > 0f && distance < SafeLength(image) && candidateScore >= Unit(config.ConvergingThreatThreshold)) converging = true;
                    }
                if (converging) { result.Converging++; convergingTotal += score; }
                if (score > worst) { worst = score; worstConverging = converging; }
                if (record)
                    diagnostics.NearbyBodies.Add(new AiBodyDiagnostic { Body = body, Risk = score, PredictionFrames = duration });
                if (record && score > 0f)
                {
                    AiThreatDiagnostic prediction = new AiThreatDiagnostic();
                    prediction.CollisionPoint = Wrap(ship + velocity * t, min, size);
                    prediction.Score = score; prediction.TimeToClosest = t;
                    diagnostics.Threats.Add(prediction);
                }
            }
            result.Score = Unit(worst + NonNegative(config.AggregateThreatWeight)
                * Math.Max(0f, convergingTotal - (worstConverging ? worst : 0f)));
            return result;
        }

        private EscapeChoice ChooseEscape(AiFrame frame, Vector2 ship, Vector2 velocity, float heading, Vector2 min, Vector2 size, float radius)
        {
            int directions = Math.Max(1, Math.Min(64, config.EscapeDirections));
            float safetyWindow = Math.Min(240f, Math.Max(NonNegative(config.ImminentCollisionFrames), NonNegative(config.MultiThreatCollisionFrames)));
            int frames = Math.Max(1, Math.Min(240, Math.Max(config.EscapeSimulationFrames, (int)Math.Ceiling(safetyWindow))));
            int step = Math.Max(1, Math.Min(frames, config.EscapeSampleStep));
            EscapeChoice best = new EscapeChoice { Cost = float.PositiveInfinity, FirstCollision = -1f };
            float latestCollision = 0f;
            int candidates = directions + 1 + (hasEscapeHeading ? 1 : 0);
            for (int i = 0; i < candidates; i++)
            {
                bool thrust = i != directions && (i != directions + 1 || escapeThrust);
                float angle = i < directions ? NormalizeAngle(heading + 360f * i / directions)
                    : (i == directions ? heading : escapeHeading);
                Vector2 position = ship, v = velocity, sampleStart = ship, sampleDisplacement = Vector2.Zero;
                if (config.EnableDiagnostics || config.EnableEscapeAlternatives)
                {
                    candidatePath.Clear();
                    candidatePath.Add(ship);
                }
                int sampleTime = 0, simulatedSteering = steeringDirection;
                float h = heading, risk = 0f, firstCollision = float.PositiveInfinity;
                for (int t = 1; t <= frames; t++)
                {
                    float delta = AngleDelta(h, angle);
                    bool applyThrust = thrust && Math.Abs(delta) <= Clamp(NonNegative(config.ThrustAngleDegrees), 0f, 180f);
                    simulatedSteering = SteeringDirection(delta, simulatedSteering);
                    float turn = NonNegative(frame.RotationDegreesPerFrame);
                    h = NormalizeAngle(h + simulatedSteering * turn);
                    if (applyThrust)
                    {
                        float priorSpeed = SafeLength(v);
                        v += UnitVector(h) * NonNegative(frame.Acceleration);
                        float speed = SafeLength(v), maxSpeed = NonNegative(frame.MaxSpeed);
                        float limit = Math.Max(priorSpeed, maxSpeed);
                        if (maxSpeed > Epsilon && speed > limit) v *= limit / speed;
                    }
                    sampleDisplacement += v;
                    position = Wrap(position + v, min, size);
                    if (t % step != 0 && t != frames) continue;
                    if (config.EnableDiagnostics || config.EnableEscapeAlternatives) candidatePath.Add(position);
                    float elapsed = t - sampleTime;
                    Vector2 sampleVelocity = sampleDisplacement / elapsed;
                    for (int j = 0; j < nearbyThreats.Count; j++)
                    {
                        AiBody body = frame.Bodies[nearbyThreats[j]];
                        float duration = Math.Min(elapsed, Lifetime(body) - sampleTime);
                        if (duration <= 0f) continue;
                        Vector2 bv = SafeVector(body.Velocity);
                        Vector2 bodyPosition = SafeVector(body.Position) + bv * sampleTime;
                        if (IsUfo(body.Kind) && size.X > 0f)
                        {
                            if (bodyPosition.X < min.X || bodyPosition.X >= (double)min.X + size.X) continue;
                            if (bv.X > 0f) duration = Math.Min(duration, (min.X + size.X - bodyPosition.X) / bv.X);
                            else if (bv.X < 0f) duration = Math.Min(duration, (min.X - bodyPosition.X) / bv.X);
                        }
                        Vector2 relative = Relative(sampleStart, WrapBody(bodyPosition, min, size, body.Kind), size, body.Kind);
                        Vector2 rv = bv - sampleVelocity;
                        float physical = radius + NonNegative(body.Radius);
                        float combined = physical + NonNegative(config.CollisionMargin);
                        double reach = (double)SafeLength(rv) * duration + combined + NonNegative(config.DangerDistance);
                        Vector2 nearest = Relative(sampleStart, WrapBody(bodyPosition, min, size, body.Kind), size, AiTargetKind.SmallAsteroid);
                        if (SafeLength(nearest) > reach) continue;
                        int xs = size.X <= 0f ? 0 : 1;
                        int ys = size.Y <= 0f ? 0 : 1;
                        for (int x = -xs; x <= xs; x++)
                            for (int y = -ys; y <= ys; y++)
                            {
                                Vector2 image = relative + new Vector2(x * size.X, y * size.Y);
                                float closest = ClosestTime(image, rv, duration);
                                float distance = SafeLength(image + rv * closest);
                                risk = Math.Max(risk, DangerScore(distance, combined, sampleTime + closest, frames));
                                float hit = CollisionTime(image, rv, physical, duration);
                                if (hit < float.PositiveInfinity) firstCollision = Math.Min(firstCollision, sampleTime + hit);
                            }
                    }
                    sampleStart = position;
                    sampleDisplacement = Vector2.Zero;
                    sampleTime = t;
                }
                float cost = risk + NonNegative(config.EscapeTurnPenalty) * Math.Abs(AngleDelta(heading, angle)) / 180f;
                if (SafeLength(velocity) > Epsilon)
                    cost += NonNegative(config.EscapeMomentumPenalty) * Math.Abs(AngleDelta(DirectionAngle(velocity), angle)) / 180f;
                if (hasEscapeHeading && thrust == escapeThrust && Math.Abs(AngleDelta(escapeHeading, angle)) < 0.1f)
                    cost -= NonNegative(config.EscapeSwitchMargin);
                if (config.EnableEscapeAlternatives)
                {
                    int index = diagnostics.EscapeAlternativeCount++;
                    if (index == diagnostics.EscapeAlternatives.Count)
                        diagnostics.EscapeAlternatives.Add(new AiEscapeDiagnostic());
                    AiEscapeDiagnostic candidate = diagnostics.EscapeAlternatives[index];
                    candidate.Path.Clear();
                    candidate.Path.AddRange(candidatePath);
                    candidate.Risk = risk;
                    candidate.FirstCollision = firstCollision;
                }
                if (firstCollision > latestCollision) latestCollision = firstCollision;
                bool safer = firstCollision > best.FirstCollision && best.FirstCollision <= safetyWindow;
                bool equallySafe = firstCollision > safetyWindow && best.FirstCollision > safetyWindow;
                if (safer || (equallySafe && cost < best.Cost))
                {
                    best = new EscapeChoice { Heading = angle, Cost = cost, FirstCollision = firstCollision, Thrust = thrust };
                    if (config.EnableEscapeAlternatives) diagnostics.SelectedEscapeIndex = i;
                    if (config.EnableDiagnostics)
                    {
                        diagnostics.EscapePath.Clear();
                        diagnostics.EscapePath.AddRange(candidatePath);
                    }
                }
            }
            best.FirstCollision = latestCollision;
            return best;
        }

        private static float CollisionTime(Vector2 relative, Vector2 velocity, float radius, float duration)
        {
            double c = (double)relative.X * relative.X + (double)relative.Y * relative.Y - (double)radius * radius;
            if (c <= 0) return 0f;
            double a = (double)velocity.X * velocity.X + (double)velocity.Y * velocity.Y;
            double b = 2 * ((double)relative.X * velocity.X + (double)relative.Y * velocity.Y);
            double t = FirstRoot(a, b, c);
            return t >= 0 && t <= duration ? (float)t : float.PositiveInfinity;
        }

        private float DangerScore(float distance, float combined, float t, float horizon)
        {
            float range = NonNegative(config.DangerDistance);
            float proximity = range > Epsilon ? Unit((combined + range - distance) / range) : (distance <= combined ? 1f : 0f);
            float urgency = horizon > Epsilon ? 1f - 0.7f * Unit(t / horizon) : 1f;
            return Unit(proximity * urgency);
        }

        private void Steer(float heading, float desired, float rotation)
        {
            steeringDirection = SteeringDirection(AngleDelta(heading, desired), steeringDirection);
            decision.Left = steeringDirection > 0;
            decision.Right = steeringDirection < 0;
        }

        private int SteeringDirection(float delta, int current)
        {
            float tolerance = Clamp(NonNegative(config.SteeringToleranceDegrees), 0f, 180f);
            float hysteresis = NonNegative(config.SteeringHysteresisDegrees);
            if (Math.Abs(delta) <= tolerance) return 0;
            if (current == 0 && Math.Abs(delta) > tolerance + hysteresis) return delta > 0f ? 1 : -1;
            if (current != 0 && delta * current < 0f)
                return Math.Abs(delta) > tolerance + hysteresis ? (delta > 0f ? 1 : -1) : 0;
            return current;
        }

        private float Priority(AiTargetKind kind)
        {
            switch (kind)
            {
                case AiTargetKind.SmallUfo: return Safe(config.SmallUfoPriority);
                case AiTargetKind.LargeUfo: return Safe(config.LargeUfoPriority);
                case AiTargetKind.SmallAsteroid: return Safe(config.SmallAsteroidPriority);
                case AiTargetKind.MediumAsteroid: return Safe(config.MediumAsteroidPriority);
                case AiTargetKind.LargeAsteroid: return Safe(config.LargeAsteroidPriority);
                default: return 0f;
            }
        }

        private float SmallRockBonus(AiTargetKind kind)
        {
            if (!config.PrioritizeSmallRocks) return 0f;
            switch (kind)
            {
                case AiTargetKind.SmallAsteroid: return NonNegative(config.SmallRockBonus);
                case AiTargetKind.MediumAsteroid: return NonNegative(config.MediumRockBonus);
                default: return 0f;
            }
        }

        private static bool IsTarget(AiTargetKind kind) { return kind >= AiTargetKind.SmallUfo && kind <= AiTargetKind.LargeAsteroid; }
        private static bool IsUfo(AiTargetKind kind) { return kind == AiTargetKind.SmallUfo || kind == AiTargetKind.LargeUfo; }
        private static float Lifetime(AiBody body) { return float.IsPositiveInfinity(body.RemainingFrames) ? float.MaxValue : NonNegative(body.RemainingFrames); }
        private static float Safe(float v) { return float.IsNaN(v) || float.IsInfinity(v) ? 0f : v; }
        private static float NonNegative(float v) { return Math.Max(0f, Safe(v)); }
        private static float Clamp(float v, float min, float max) { return Math.Max(min, Math.Min(max, v)); }
        private static float Unit(float v) { return Clamp(Safe(v), 0f, 1f); }
        private static Vector2 SafeVector(Vector2 v) { return new Vector2(Safe(v.X), Safe(v.Y)); }
        private static float Extent(float min, float max) { double d = (double)max - min; return d > 0 && d <= float.MaxValue ? (float)d : 0f; }
        private static float SafeLength(Vector2 v)
        {
            double x = Safe(v.X), y = Safe(v.Y), d = Math.Sqrt(x * x + y * y);
            return d >= float.MaxValue ? float.MaxValue : (float)d;
        }
        private static float NormalizeAngle(float angle) { angle = Safe(angle) % 360f; return angle < 0 ? angle + 360f : angle; }
        private static float AngleDelta(float from, float to) { float d = NormalizeAngle(to) - NormalizeAngle(from); if (d > 180f) d -= 360f; if (d <= -180f) d += 360f; return d; }
        private static float DirectionAngle(Vector2 v) { return NormalizeAngle((float)(Math.Atan2(v.Y, v.X) * 180.0 / Math.PI)); }
        private static Vector2 UnitVector(float angle) { double r = angle * Math.PI / 180.0; return new Vector2((float)Math.Cos(r), (float)Math.Sin(r)); }
        private static float WrapAxis(float value, float min, float size)
        {
            if (size <= 0f) return Safe(value);
            double r = ((double)Safe(value) - min) % size;
            if (r < 0) r += size;
            return Safe((float)(min + r));
        }
        private static Vector2 Wrap(Vector2 p, Vector2 min, Vector2 size) { return new Vector2(WrapAxis(p.X, min.X, size.X), WrapAxis(p.Y, min.Y, size.Y)); }
        private static Vector2 WrapBody(Vector2 p, Vector2 min, Vector2 size, AiTargetKind kind) { return new Vector2(IsUfo(kind) ? Safe(p.X) : WrapAxis(p.X, min.X, size.X), WrapAxis(p.Y, min.Y, size.Y)); }
        private static Vector2 Relative(Vector2 from, Vector2 to, Vector2 size, AiTargetKind kind)
        {
            float x = Safe(to.X - from.X), y = Safe(to.Y - from.Y);
            if (!IsUfo(kind) && size.X > 0) { x %= size.X; if (x > size.X / 2) x -= size.X; else if (x < -size.X / 2) x += size.X; }
            if (size.Y > 0) { y %= size.Y; if (y > size.Y / 2) y -= size.Y; else if (y < -size.Y / 2) y += size.Y; }
            return new Vector2(x, y);
        }
        private static float ClosestTime(Vector2 relative, Vector2 velocity, float duration)
        {
            relative = SafeVector(relative);
            velocity = SafeVector(velocity);
            double vx = velocity.X, vy = velocity.Y, denom = vx * vx + vy * vy;
            if (denom <= Epsilon) return 0f;
            double t = -((double)relative.X * vx + (double)relative.Y * vy) / denom;
            return (float)Math.Max(0, Math.Min(duration, t));
        }
        private static double FirstRoot(double a, double b, double c)
        {
            if (Math.Abs(c) < 1e-10) return 0;
            if (Math.Abs(a) < 1e-10) return Math.Abs(b) < 1e-10 ? -1 : ( -c / b >= 0 ? -c / b : -1 );
            double disc = b * b - 4 * a * c;
            if (disc < 0 || double.IsNaN(disc)) return -1;
            double root = Math.Sqrt(disc), t1 = (-b - root) / (2 * a), t2 = (-b + root) / (2 * a);
            if (t1 >= 0 && t2 >= 0) return Math.Min(t1, t2);
            return t1 >= 0 ? t1 : (t2 >= 0 ? t2 : -1);
        }
        private void ClearDecision() { decision.Left = decision.Right = decision.Thrust = decision.Fire = decision.Hyperspace = decision.Shield = false; }
        private void ClearDiagnostics()
        {
            diagnostics.State = AiState.Search; diagnostics.TargetKind = null; diagnostics.TargetPriority = 0f;
            diagnostics.ShieldActive = false;
            diagnostics.CenterReturnActive = false;
            diagnostics.HyperspaceCooldownFrames = 0;
            diagnostics.SelectedTargetId = null;
            diagnostics.EscapeAlternativeCount = 0;
            diagnostics.SelectedEscapeIndex = -1;
            diagnostics.TargetRankings.Clear();
            diagnostics.ShipPosition = Vector2.Zero; diagnostics.BorderMin = Vector2.Zero; diagnostics.BorderMax = Vector2.Zero;
            diagnostics.DesiredHeadingDegrees = 0f; diagnostics.InterceptionPoint = null; diagnostics.TargetPosition = null; diagnostics.EscapeHeadingDegrees = null;
            diagnostics.FiringPosition = null; diagnostics.AimVector = null; diagnostics.TargetDisplacement = null;
            diagnostics.EscapePath.Clear();
            diagnostics.Threats.Clear();
            diagnostics.NearbyBodies.Clear();
        }
    }
}
