using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    /// <summary>
    /// Temporary batch runner: Unity only accepts one class per -testFilter, and each batch start
    /// costs minutes. This runs the suites added during the Evolution 3.0 operation in one pass and
    /// reports every failure together instead of stopping at the first.
    /// </summary>
    public sealed class DarklightEvolutionBatch
    {
        static readonly StringBuilder report = new StringBuilder();

        [UnityTest, Timeout(3000000)]
        public IEnumerator RunEvolutionSuites()
        {
            var failures = new List<string>();
            yield return Suite(new DarklightCheckpointRouteWalkPlayTests(), failures);
            yield return Suite(new DarklightHudLegibilityPlayTests(), failures);
            yield return Suite(new DarklightCombatResponsivenessPlayTests(), failures);
            yield return Suite(new DarklightLightingCoveragePlayTests(), failures);
            Debug.Log(report.ToString());
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        static IEnumerator Suite(object instance, List<string> failures)
        {
            var type = instance.GetType();
            var setup = type.GetMethod("LoadCampaign");
            if (setup != null) yield return (IEnumerator)setup.Invoke(instance, null);
            foreach (var method in type.GetMethods())
            {
                if (method.GetParameters().Length != 0 || method.ReturnType != typeof(IEnumerator)) continue;
                bool isTest = false;
                foreach (var attribute in method.GetCustomAttributes(true))
                    if (attribute.GetType().Name == "UnityTestAttribute") isTest = true;
                if (!isTest) continue;
                string name = type.Name + "." + method.Name;
                var state = new List<string>();
                var runner = RunOne(instance, method, name, failures, state);
                yield return runner;
            }
            var teardown = type.GetMethod("TearDown");
            if (teardown != null) teardown.Invoke(instance, null);
        }

        static IEnumerator RunOne(object instance, System.Reflection.MethodInfo method, string name,
            List<string> failures, List<string> state)
        {
            var enumerator = (IEnumerator)method.Invoke(instance, null);
            while (true)
            {
                object current = null;
                bool moved;
                try { moved = enumerator.MoveNext(); }
                catch (System.Exception error)
                {
                    failures.Add(name + ": " + error.GetType().Name + ": " + error.Message);
                    report.AppendLine("FAIL " + name + " → " + error.Message);
                    yield break;
                }
                if (!moved) break;
                current = enumerator.Current;
                yield return current;
            }
            report.AppendLine("PASS " + name);
        }
    }
}
