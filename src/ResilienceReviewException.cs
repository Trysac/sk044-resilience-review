using System;

namespace Trysac.ResilienceReview;

/// <summary>
/// Base exception for all errors thrown by the ResilienceReview library.
/// </summary>
public class ResilienceReviewException : ArgumentException
{
    /// <summary>
    /// Gets the stable machine-readable error code.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResilienceReviewException"/> class with a default message.
    /// </summary>
    public ResilienceReviewException()
        : this("ERR_INVALID_ARGUMENT", "Invalid argument provided to ResilienceReview.")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResilienceReviewException"/> class with a custom message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public ResilienceReviewException(string message)
        : this("ERR_INVALID_ARGUMENT", message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResilienceReviewException"/> class with a message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public ResilienceReviewException(string message, Exception innerException)
        : this("ERR_INVALID_ARGUMENT", message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResilienceReviewException"/> class with a code and message.
    /// </summary>
    /// <param name="code">The machine-readable error code.</param>
    /// <param name="message">The error message (truncated to 200 characters if longer).</param>
    public ResilienceReviewException(string code, string message)
        : base(TruncateMessage(message))
    {
        ArgumentNullException.ThrowIfNull(code);
        Code = code;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResilienceReviewException"/> class with a code, message, and inner exception.
    /// </summary>
    /// <param name="code">The machine-readable error code.</param>
    /// <param name="message">The error message (truncated to 200 characters if longer).</param>
    /// <param name="innerException">The inner exception.</param>
    public ResilienceReviewException(string code, string message, Exception innerException)
        : base(TruncateMessage(message), innerException)
    {
        ArgumentNullException.ThrowIfNull(code);
        Code = code;
    }

    private static string TruncateMessage(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return "An error occurred in ResilienceReview.";
        }

        return message.Length <= 200 ? message : message[..197] + "...";
    }
}
