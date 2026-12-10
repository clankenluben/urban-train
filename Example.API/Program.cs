using Autofac;
using Autofac.Extensions.DependencyInjection;
using AutoMapper;
using Microsoft.OpenApi.Models;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder =>
{
  containerBuilder.RegisterModule(new Example.Core.Infrastructure.AutofacInstaller());
  containerBuilder.RegisterModule(new Example.Implementation.Infrastructure.ServiceInstaller());
  containerBuilder.RegisterModule(new Example.Repository.Infrastructure.RepositoryInstaller());

  var assemblies = AppDomain.CurrentDomain.GetAssemblies()
    .Where(a => a.FullName != null && a.FullName.StartsWith("Example", StringComparison.Ordinal))
    .ToArray();

  containerBuilder.RegisterAssemblyTypes(assemblies)
    .AssignableTo<Profile>()
    .As<Profile>()
    .InstancePerLifetimeScope();

  containerBuilder.Register(ctx =>
  {
    var profiles = ctx.Resolve<IEnumerable<Profile>>();
    var config = new MapperConfiguration(cfg =>
    {
      foreach (var profile in profiles)
      {
        cfg.AddProfile(profile);
      }
    });

    return config;
  })
  .AsSelf()
  .SingleInstance();

  containerBuilder.Register(ctx =>
  {
    var config = ctx.Resolve<MapperConfiguration>();
    return config.CreateMapper(ctx.Resolve);
  })
  .As<IMapper>()
  .InstancePerLifetimeScope();
});

builder.Services
  .AddControllers()
  .AddJsonOptions(options =>
  {
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
  });
builder.Services.AddAuthorization();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
  c.SwaggerDoc("v1", new OpenApiInfo
  {
    Title = "Example API",
    Version = "v1"
  });

  c.SwaggerDoc("example-items", new OpenApiInfo
  {
    Title = "Example Items API",
    Version = "v1"
  });

  c.DocInclusionPredicate((docName, apiDesc) =>
  {
    if (docName == "v1")
    {
      return true;
    }

    return apiDesc.GroupName == docName;
  });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
  app.UseSwagger();
  app.UseSwaggerUI(c =>
  {
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Example.API v1");
    c.SwaggerEndpoint("/swagger/example-items/swagger.json", "Example Items API v1");
  });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
