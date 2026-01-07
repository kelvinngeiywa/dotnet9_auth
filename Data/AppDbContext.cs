using AuthDotnet9.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthDotnet9.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options):DbContext(options)
{
    public DbSet<User> users {get;set;}
}