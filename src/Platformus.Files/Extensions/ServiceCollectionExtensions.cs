// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platformus.Core.Domain.Services.Extensions;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.Files.Extensions;

/// <summary>
/// Registration of the file delivery services.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers the file delivery services: the image options (the "Images" configuration section, validated on start),
  /// the image processor (<see cref="ImageSharpImageProcessor"/>, if another <see cref="IImageProcessor"/> isn't
  /// registered), the file storage (in the file system, if another one isn't registered), and the services that check
  /// the tokens of the private files and the signatures of the processed images (see <see cref="FileTokenService"/> and
  /// <see cref="ImageUrlSigner"/>). The delivery finds the files in the database, so the application needs the services
  /// of Platformus too (a separate one that delivers the files needs the same database, server key, and
  /// <c>FileStorage:BaseUrl</c>). The application calls it together with
  /// <see cref="EndpointRouteBuilderExtensions.MapPlatformusFiles"/>.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  public static IServiceCollection AddPlatformusFiles(this IServiceCollection services)
  {
    services.AddPlatformusFileStorage();
    services.AddOptions<ImageOptions>().BindConfiguration(ImageOptions.SectionName)
      .Validate(options => options.AreSizesValid(), $"{ImageOptions.SectionName}:Sizes must be like \"w480\", \"h600\", \"w480-h360\", or \"w400-h400-contain\", and not larger than {ImageOptions.SectionName}:MaxSize.")
      .ValidateOnStart();
    services.TryAddSingleton<IImageProcessor, ImageSharpImageProcessor>();
    return services;
  }
}
