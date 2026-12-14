using SimpleAgent.Abstractions;

namespace SimpleAgent.Tools;

/// <summary>Shares a single download policy for pages and documents.</summary>
internal interface IWebReader : IWebDocumentReader, IWebPageReader { }
