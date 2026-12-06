using BenchmarkDotNet.Attributes;
using Microsoft.VSDiagnostics;
using System;
using System.Collections;
using System.Reflection;

namespace AutoRoids.Benchmarks
{
    [CPUUsageDiagnoser]
    [MemoryDiagnoser]
    public class ClsCreateExplodeBenchmark
    {
        private object _createExplode;
        private MethodInfo _addExplode;
        private FieldInfo _lstExplodeField;
        private object[] _addExplodeArgsDefaultBurst;

        [GlobalSetup]
        public void Setup()
        {
            Assembly autoRoidsAssembly = Assembly.Load("AutoRoids");

            Type createExplodeType = autoRoidsAssembly.GetType("AutoRoids.GameBuild.CreateLevel.clsCreateExplode", true);
            _createExplode = Activator.CreateInstance(createExplodeType, true);
            Type point2dType = Type.GetType("Autodesk.AutoCAD.Geometry.Point2d, Acdbmgd", true);
            _addExplode = createExplodeType.GetMethod(
                "AddExplode",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new Type[] { point2dType, typeof(double), typeof(int) },
                null);

            Type staticRockType = autoRoidsAssembly.GetType("AutoRoids.Common.Static.StaticRock", true);
            _lstExplodeField = staticRockType.GetField("lstExplode", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

            object ptOrigin = Activator.CreateInstance(point2dType, new object[] { 0.0, 0.0 });

            _addExplodeArgsDefaultBurst = new object[] { ptOrigin, 1.0, 1 };
        }

        [IterationSetup]
        public void IterationSetup()
        {
            IList lstExplode = _lstExplodeField.GetValue(null) as IList;
            if (lstExplode != null)
                lstExplode.Clear();
        }

        [Benchmark]
        public object AddExplode_DefaultBurst()
        {
            return _addExplode.Invoke(_createExplode, _addExplodeArgsDefaultBurst);
        }
    }
}