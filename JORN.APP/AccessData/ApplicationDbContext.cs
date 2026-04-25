
using JORN.APP.AccessData.models.models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JORN.APP.AccessData;
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int> {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }


        protected override void OnModelCreating(ModelBuilder builder) {
            base.OnModelCreating(builder);
            
            builder.Entity<ApplicationUser>().ToTable("usuarios");
            builder.Entity<IdentityRole<int>>().ToTable("roles");
            builder.Entity<IdentityUserRole<int>>().ToTable("usuarios__Roles");
            builder.Entity<IdentityUserClaim<int>>().ToTable("usuarios__Claims");
            builder.Entity<IdentityUserLogin<int>>().ToTable("usuarios__Logins");
            builder.Entity<IdentityRoleClaim<int>>().ToTable("roles__Claims");
            builder.Entity<IdentityUserToken<int>>().ToTable("usuarios__Tokens");
            builder.Entity<IdentityUserToken<int>>().ToTable("usuarios__Tokens");
    }
    }

    
