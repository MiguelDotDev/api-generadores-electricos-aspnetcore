using APIGeneradoresLiverpool.Data;
using APIGeneradoresLiverpool.Infraestructure;
using APIGeneradoresLiverpool.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("MiPoliticaCors", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

//Agregar Clases de Servicio
builder.Services.AddScoped<ISubestacionService, SubestacionServices>();
builder.Services.AddScoped<IGeneradoresService, GeneradoresService>();
builder.Services.AddScoped<IDatosGeneradorService, DatosGeneradorService>();

var app = builder.Build();

app.UseHttpsRedirection();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("MiPoliticaCors");

app.UseAuthorization();

app.MapControllers();

app.Run();
