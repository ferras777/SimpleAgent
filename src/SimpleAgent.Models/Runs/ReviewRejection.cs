namespace SimpleAgent.Models.Runs;

/// <summary>Local validation failure that can be reported without recording a reviewer's text.</summary>
public enum ReviewRejection
{
    /// <summary>The response failed strict JSON deserialization.</summary>
    MalformedPayload,

    /// <summary>The response was empty, lacked a reason or exceeded the reference limit.</summary>
    InvalidPayload,

    /// <summary>A reference lacked a nonblank passage.</summary>
    EmptyQuote,

    /// <summary>The reviewer referenced an output outside the visible evidence.</summary>
    UnknownEvidence,

    /// <summary>The quoted passage did not occur verbatim in the specified output.</summary>
    QuoteMismatch,

    /// <summary>A replacement or revised draft lacked a required citation.</summary>
    MissingEvidence,

    /// <summary>The verdict was unknown or incompatible with the correction field.</summary>
    InvalidVerdict,

    /// <summary>The replacement failed the desktop rendering contract.</summary>
    InvalidWidget
}
