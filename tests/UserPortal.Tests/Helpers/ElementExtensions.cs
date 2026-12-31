using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace UserPortal.Tests.Helpers;

/// <summary>
/// Short helpers for typing into inputs that use @bind (onchange) or @bind:event="oninput".
/// </summary>
public static class ElementExtensions
{
    public static void SetChange(this IElement element, object? value) =>
        element.Change(new ChangeEventArgs { Value = value });

    public static void SetInput(this IElement element, string value) =>
        element.Input(new ChangeEventArgs { Value = value });
}
