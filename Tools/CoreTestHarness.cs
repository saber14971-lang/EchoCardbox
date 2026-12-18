using System;
using EchoCardbox.Core;

internal static class CoreTestHarness
{
    private static int Main()
    {
        try
        {
            Console.WriteLine(CoreSelfTest.Run());
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }
}
