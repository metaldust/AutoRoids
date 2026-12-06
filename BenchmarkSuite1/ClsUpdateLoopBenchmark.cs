using BenchmarkDotNet.Attributes;
using Microsoft.VSDiagnostics;
using System;
using System.Reflection;

namespace AutoRoids.Benchmarks
{
    [CPUUsageDiagnoser]
    public class ClsUpdateLoopBenchmark
    {
        private object _updateLoop;
        private MethodInfo _gameLoop;
        private object[] _argsNoUpdate;
        [GlobalSetup]
        public void Setup()
        {
            Assembly autoRoidsAssembly = Assembly.Load("AutoRoids");
            Type updateLoopType = autoRoidsAssembly.GetType("AutoRoids.Engine.EngineUpdate.clsUpdateLoop", true);
            _updateLoop = Activator.CreateInstance(updateLoopType, true);
            _gameLoop = updateLoopType.GetMethod("GameLoop", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            _argsNoUpdate = new object[]
            {
                0,
                1000
            };
        }

        [Benchmark]
        public object GameLoop_NoUpdateDue()
        {
            return _gameLoop.Invoke(_updateLoop, _argsNoUpdate);
        }
    }
}