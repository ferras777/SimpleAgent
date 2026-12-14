using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using SealBot.Answers;

namespace SealBot;

/// <summary>Keeps user text, notices and execution failures separate from model-supplied Markdown.</summary>
internal enum MessageKind { User, Answer, Notice, Error }
