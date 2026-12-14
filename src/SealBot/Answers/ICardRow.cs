using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>Supplies the same row content to screen readers and Copy answer.</summary>
internal interface ICardRow
{
    string CopyText { get; }
}
