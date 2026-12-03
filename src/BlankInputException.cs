using System;

namespace Trysac.ResilienceReview;

/// <summary>The input text was empty or contained only whitespace.</summary>
public sealed class BlankInputException : ResilienceReviewException
{
    /// <summary>Creates the exception with its default message.</summary>
    public BlankInputException()
        : base("ERR_BLANK_INPUT", "input is blank")
    {
    }

    /// <summary>Creates the exception with a custom message.</summary>
    /// <param name="message">The error message.</param>
    public BlankInputException(string message)
        : base("ERR_BLANK_INPUT", message)
    {
    }

    /// <summary>Creates the exception with a custom message and inner cause.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The underlying cause.</param>
    public BlankInputException(string message, Exception innerException)
        : base("ERR_BLANK_INPUT", message, innerException)
    {
    }
}
