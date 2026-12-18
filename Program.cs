using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("RentalConnection")));

builder.Services.AddSingleton<ReviewService>();

builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddSingleton<IReviewRepository, ReviewRepository>();

builder.Services.AddScoped<MovieRental.Services.IMovieService, MovieRental.Services.MovieService>();
builder.Services.AddScoped<MovieRental.Services.IGenreService, MovieRental.Services.GenreService>();
builder.Services.AddScoped<MovieRental.Services.ICustomerService, MovieRental.Services.CustomerService>();
builder.Services.AddScoped<MovieRental.Services.IRentalService, MovieRental.Services.RentalService>();
builder.Services.AddScoped<MovieRental.Services.IReviewService, MovieRental.Services.ReviewService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
