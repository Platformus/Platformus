// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.Website.Images;

/// <summary>
/// URLs of the images of the site, e.g. for the backgrounds in CSS or the images of the social networks
/// (<c>@Url.Image(Model["Image"], width: 1200)</c>).
/// </summary>
public static class UrlHelperExtensions
{
  /// <summary>
  /// Returns the URL of the image, resized if the width or the height is set (the vector and the animated images aren't
  /// resized).
  /// </summary>
  /// <param name="url">URL helper.</param>
  /// <param name="image">Image: the value of an image member of an object.</param>
  /// <param name="width">Width in pixels.</param>
  /// <param name="height">Height in pixels.</param>
  /// <returns>The URL, or <c>null</c> if the image isn't set.</returns>
  public static string? Image(this IUrlHelper url, object? image, int? width = null, int? height = null)
  {
    IServiceProvider services = url.ActionContext.HttpContext.RequestServices;

    return Images.Image.From(image, services.GetRequiredService<FileUrlBuilder>())?.GetUrl(services.GetRequiredService<ImageUrlSigner>(), width, height);
  }
}
