using AutoRoids.UserFormCode;
using BenchmarkDotNet.Attributes;
using Microsoft.VSDiagnostics;
using System;
using System.Reflection;

namespace AutoRoids.Benchmarks
{
    [CPUUsageDiagnoser]
    public class ClsRegIdleDelayBenchmark
    {
        private object _reg;
        private MethodInfo _getIdleDelay;
        private object[] _getIdleDelayArgs;

        [GlobalSetup]
        public void Setup()
        {
            Assembly autoRoidsAssembly = Assembly.Load("AutoRoids");
            Type regType = autoRoidsAssembly.GetType("AutoRoids.UserFormCode.clsReg", true);
            _reg = Activator.CreateInstance(regType, true);
            _getIdleDelay = regType.GetMethod("GetIdleDelay", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            _getIdleDelayArgs = new object[] { 0 };
        }

        [Benchmark]
        public string GetIdleDelay_ValueAndParse()
        {
            return (string)_getIdleDelay.Invoke(_reg, _getIdleDelayArgs);
        }
    }
}