using System.Text;

namespace CpeuiBuild;

internal static class Program
{
    private static int Main(string[] args)
    {
        // InfoAddict ships text files in legacy code pages (for example ISO-8859-2);
        // register the provider so reading or parsing them never fails.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        try
        {
            var options = Options.Parse(args);
            if (options.ShowHelp)
            {
                Options.PrintHelp();
                return 0;
            }

            var context = BuildContext.Create(options);
            if (options.CaptureFrom is not null)
            {
                return CaptureStep.Run(context, options.CaptureFrom);
            }

            return new BuildRunner(context).Run();
        }
        catch (BuildException exception)
        {
            Console.Error.WriteLine("FAIL  " + exception.Message);
            return 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("UNEXPECTED  " + exception);
            return 2;
        }
    }
}
