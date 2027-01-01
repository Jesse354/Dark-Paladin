// LOCAL TEST RUNNER ONLY. Not part of the Unity project.
using System;
using System.Reflection;
using NUnit.Framework;

public static class TestRunner
{
    public static int Main()
    {
        int pass = 0, fail = 0;
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
        {
            if (type.GetCustomAttributes(typeof(TestFixtureAttribute), false).Length == 0) continue;
            foreach (var m in type.GetMethods())
            {
                if (m.GetCustomAttributes(typeof(TestAttribute), false).Length == 0) continue;
                object inst = Activator.CreateInstance(type);
                try
                {
                    foreach (var s in type.GetMethods())
                        if (s.GetCustomAttributes(typeof(SetUpAttribute), false).Length > 0) s.Invoke(inst, null);
                    m.Invoke(inst, null);
                    pass++;
                    Console.WriteLine("PASS " + type.Name + "." + m.Name);
                }
                catch (Exception ex)
                {
                    fail++;
                    var inner = ex.InnerException ?? ex;
                    Console.WriteLine("FAIL " + type.Name + "." + m.Name + ": " + inner.Message);
                }
            }
        }
        Console.WriteLine("Passed: " + pass + "  Failed: " + fail);
        return fail == 0 ? 0 : 1;
    }
}
