using RemoteJobFinder.Api.Services;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using RemoteJobFinder.Models;
using RemoteJobFinder.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();

builder.Services.AddHttpClient<RemotiveService>(c =>
{
    c.BaseAddress = new Uri("https://remotive.com/api/");
    c.DefaultRequestHeaders.UserAgent.ParseAdd("RemoteJobFinder/1.0");
    c.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddHttpClient<RemoteOkService>(c =>
{
    c.BaseAddress = new Uri("https://remoteok.com/");
    c.DefaultRequestHeaders.UserAgent.ParseAdd("RemoteJobFinder/1.0");
    c.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddHttpClient<HimalayasService>(c =>
{
    c.BaseAddress = new Uri("https://himalayas.app/");
    c.DefaultRequestHeaders.UserAgent.ParseAdd("RemoteJobFinder/1.0");
    c.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddHttpClient<JobicyService>(c =>
{
    c.BaseAddress = new Uri("https://jobicy.com/");
    c.DefaultRequestHeaders.UserAgent.ParseAdd("RemoteJobFinder/1.0");
    c.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddHttpClient<WeWorkRemotelyService>(c =>
{
    c.BaseAddress = new Uri("https://weworkremotely.com/");
    c.DefaultRequestHeaders.UserAgent.ParseAdd("RemoteJobFinder/1.0");
    c.DefaultRequestHeaders.Accept.ParseAdd("application/rss+xml, application/xml;q=0.9, */*;q=0.8");
    c.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddTransient<IJobProvider>(sp => sp.GetRequiredService<RemotiveService>());
builder.Services.AddTransient<IJobProvider>(sp => sp.GetRequiredService<RemoteOkService>());
builder.Services.AddTransient<IJobProvider>(sp => sp.GetRequiredService<HimalayasService>());
builder.Services.AddTransient<IJobProvider>(sp => sp.GetRequiredService<JobicyService>());
builder.Services.AddTransient<IJobProvider>(sp => sp.GetRequiredService<WeWorkRemotelyService>());
builder.Services.AddScoped<JobAggregator>();
builder.Services.AddSingleton<CvTextExtractor>();
builder.Services.AddScoped<CvReviewService>();
builder.Services.AddScoped<InterviewService>();
builder.Services.AddScoped<JobCatalog>();
builder.Services.AddSingleton<JobMatcher>();
builder.Services.AddScoped<JobIntentService>();
builder.Services.AddScoped<JobChatService>();

builder.Services.AddCors(options =>
    options.AddPolicy("Angular", p => p
        .WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.Configure<GroqOptions>(builder.Configuration.GetSection("Groq"));

builder.Services.AddHttpClient<GroqService>((sp, c) =>
{
    var opts = sp.GetRequiredService<IOptions<GroqOptions>>().Value;
    c.BaseAddress = new Uri(opts.BaseUrl);
    c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", opts.ApiKey);
    c.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddScoped<CoverLetterService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
    });
}

app.UseHttpsRedirection();

app.UseCors("Angular");

app.UseAuthorization();

app.MapControllers();

app.Run();