namespace CpeuiBuild;

/// <summary>An expected failure with a message for the user, not a stack trace.</summary>
internal sealed class BuildException : Exception
{
    public BuildException(string message) : base(message)
    {
    }
}
