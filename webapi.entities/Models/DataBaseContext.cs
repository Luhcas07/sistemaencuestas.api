using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace webapi.entities.Models;

public partial class DataBaseContext : DbContext
{
    public DataBaseContext()
    {
    }

    public DataBaseContext(DbContextOptions<DataBaseContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Area> Area { get; set; }

    public virtual DbSet<Asesor> Asesor { get; set; }

    public virtual DbSet<Atencion> Atencion { get; set; }

    public virtual DbSet<Concesionario> Concesionario { get; set; }

    public virtual DbSet<CondicionPregunta> CondicionPregunta { get; set; }

    public virtual DbSet<Cuestionario> Cuestionario { get; set; }

    public virtual DbSet<Empresa> Empresa { get; set; }

    public virtual DbSet<Encuesta> Encuesta { get; set; }

    public virtual DbSet<EstadoAtencion> EstadoAtencion { get; set; }

    public virtual DbSet<Estudio> Estudio { get; set; }

    public virtual DbSet<HotAlert> HotAlert { get; set; }

    public virtual DbSet<Indicador> Indicador { get; set; }

    public virtual DbSet<KpiCsAsesor> KpiCsAsesor { get; set; }

    public virtual DbSet<KpiCsConcesionario> KpiCsConcesionario { get; set; }

    public virtual DbSet<KpiCsEntrega> KpiCsEntrega { get; set; }

    public virtual DbSet<KpiCsIndicadorAsesor> KpiCsIndicadorAsesor { get; set; }

    public virtual DbSet<KpiCsIndicadorConcesionario> KpiCsIndicadorConcesionario { get; set; }

    public virtual DbSet<KpiCsIndicadorEntrega> KpiCsIndicadorEntrega { get; set; }

    public virtual DbSet<KpiNpsConcesionario> KpiNpsConcesionario { get; set; }

    public virtual DbSet<KpiReporteAsesor> KpiReporteAsesor { get; set; }

    public virtual DbSet<KpiReporteConcesionario> KpiReporteConcesionario { get; set; }

    public virtual DbSet<KpiReporteGeneral> KpiReporteGeneral { get; set; }

    public virtual DbSet<KpiReporteIndicadorAsesor> KpiReporteIndicadorAsesor { get; set; }

    public virtual DbSet<KpiReporteIndicadorConcesionario> KpiReporteIndicadorConcesionario { get; set; }

    public virtual DbSet<KpiReporteIndicadorGeneral> KpiReporteIndicadorGeneral { get; set; }

    public virtual DbSet<Localidad> Localidad { get; set; }

    public virtual DbSet<Marca> Marca { get; set; }

    public virtual DbSet<MarcaEstudio> MarcaEstudio { get; set; }

    public virtual DbSet<Menu> Menu { get; set; }

    public virtual DbSet<Pregunta> Pregunta { get; set; }

    public virtual DbSet<Region> Region { get; set; }

    public virtual DbSet<Respuesta> Respuesta { get; set; }

    public virtual DbSet<Rol> Rol { get; set; }

    public virtual DbSet<RolMenu> RolMenu { get; set; }

    public virtual DbSet<TipoPregunta> TipoPregunta { get; set; }

    public virtual DbSet<Usuario> Usuario { get; set; }

    public virtual DbSet<UsuarioArea> UsuarioArea { get; set; }

    public virtual DbSet<UsuarioConcesionario> UsuarioConcesionario { get; set; }

    public virtual DbSet<UsuarioLocalidad> UsuarioLocalidad { get; set; }

    public virtual DbSet<UsuarioMarca> UsuarioMarca { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Area>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Area__3214EC077EF917BD");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Descripcion).HasMaxLength(500);
            entity.Property(e => e.Estado).HasDefaultValue(true);
            entity.Property(e => e.Nombre).HasMaxLength(100);

            entity.HasMany(d => d.MarcaEstudio).WithMany(p => p.IdArea)
                .UsingEntity<Dictionary<string, object>>(
                    "MarcaEstudioArea",
                    r => r.HasOne<MarcaEstudio>().WithMany()
                        .HasForeignKey("IdMarca", "IdEstudio")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__MarcaEstudioArea__1B9317B3"),
                    l => l.HasOne<Area>().WithMany()
                        .HasForeignKey("IdArea")
                        .HasConstraintName("FK__MarcaEstu__IdAre__1A9EF37A"),
                    j =>
                    {
                        j.HasKey("IdArea", "IdMarca", "IdEstudio")
                            .HasName("PK__MarcaEst__1FCA106191DF9D80");

                        j.Property<Guid>("IdMarca");
                        j.Property<Guid>("IdEstudio");
                        j.Property<Guid>("IdArea");
                    });
        });

        modelBuilder.Entity<Asesor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Asesor__3214EC07A0336168");

            entity.HasIndex(e => e.Dni, "IX_Asesor_DNI");

            entity.HasIndex(e => e.IdConcesionario, "IX_Asesor_IdConcesionario");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Codigo).HasMaxLength(200);
            entity.Property(e => e.Correo).HasMaxLength(100);
            entity.Property(e => e.Dni)
                .HasMaxLength(15)
                .HasColumnName("DNI");
            entity.Property(e => e.Estado).HasDefaultValue(true);
            entity.Property(e => e.NombreCompleto).HasMaxLength(500);

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.Asesor)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__Asesor__IdArea__503BEA1C");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.Asesor)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__Asesor__IdConces__51300E55");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.Asesor)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_Asesor_Localidad");
        });

        modelBuilder.Entity<Atencion>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Atencion__3214EC071F019592");

            entity.HasIndex(e => e.FechaCreacion, "IX_Atencion_FechaCreacion").IsDescending();

            entity.HasIndex(e => e.IdArea, "IX_Atencion_IdArea");

            entity.HasIndex(e => e.IdAsesor, "IX_Atencion_IdAsesor");

            entity.HasIndex(e => e.IdConcesionario, "IX_Atencion_IdConcesionario");

            entity.HasIndex(e => e.IdEstadoAtencion, "IX_Atencion_IdEstadoAtencion");

            entity.HasIndex(e => e.IdEstudio, "IX_Atencion_IdEstudio");

            entity.HasIndex(e => e.IdMarca, "IX_Atencion_IdMarca");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.FechaCreacion }, "IX_Atencion_Reporte").IsDescending(false, false, false, true);

            entity.Property(e => e.AnioFabricacion).HasMaxLength(10);
            entity.Property(e => e.Cliente).HasMaxLength(200);
            entity.Property(e => e.Contacto).HasMaxLength(200);
            entity.Property(e => e.FechaCreacion).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.Modelo).HasMaxLength(100);
            entity.Property(e => e.NumeroOt).HasMaxLength(30);
            entity.Property(e => e.Odometro)
                .HasDefaultValue(0m)
                .HasColumnType("numeric(20, 2)");
            entity.Property(e => e.Placa).HasMaxLength(100);
            entity.Property(e => e.Serie).HasMaxLength(30);
            entity.Property(e => e.Telefono1).HasMaxLength(100);
            entity.Property(e => e.Telefono2).HasMaxLength(100);
            entity.Property(e => e.TipoOt).HasDefaultValue(1);
            entity.Property(e => e.TipoOt1).HasDefaultValue(1);

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.Atencion)
                .HasForeignKey(d => d.IdArea)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Atencion__IdArea__5224328E");

            entity.HasOne(d => d.IdAsesorNavigation).WithMany(p => p.Atencion)
                .HasForeignKey(d => d.IdAsesor)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Atencion__IdAses__531856C7");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.Atencion)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__Atencion__IdConc__540C7B00");

            entity.HasOne(d => d.IdCuestionarioNavigation).WithMany(p => p.Atencion)
                .HasForeignKey(d => d.IdCuestionario)
                .HasConstraintName("FK__Atencion__IdCues__55009F39");

            entity.HasOne(d => d.IdEstadoAtencionNavigation).WithMany(p => p.Atencion)
                .HasForeignKey(d => d.IdEstadoAtencion)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Atencion__IdEsta__55F4C372");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.Atencion)
                .HasForeignKey(d => d.IdEstudio)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Atencion__IdEstu__56E8E7AB");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.Atencion)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_Atencion_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.Atencion)
                .HasForeignKey(d => d.IdMarca)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Atencion__IdMarc__57DD0BE4");
        });

        modelBuilder.Entity<Concesionario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Concesio__3214EC07BD5D7FC5");

            entity.HasIndex(e => e.IdMarca, "IX_Concesionario_IdMarca");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Estado).HasDefaultValue(true);
            entity.Property(e => e.Nombre).HasMaxLength(100);

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.Concesionario)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__Concesion__IdMar__58D1301D");
        });

        modelBuilder.Entity<CondicionPregunta>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Condicio__3214EC0772A2A345");

            entity.HasIndex(e => e.IdPreguntaRef, "IX_CondicionPregunta_IdPreguntaRef");

            entity.Property(e => e.Operador).HasMaxLength(20);
            entity.Property(e => e.ValorIgual).HasMaxLength(50);

            entity.HasOne(d => d.IdPreguntaNavigation).WithMany(p => p.CondicionPreguntaIdPreguntaNavigation)
                .HasForeignKey(d => d.IdPregunta)
                .HasConstraintName("FK__Condicion__IdPre__5AB9788F");

            entity.HasOne(d => d.IdPreguntaRefNavigation).WithMany(p => p.CondicionPreguntaIdPreguntaRefNavigation)
                .HasForeignKey(d => d.IdPreguntaRef)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Condicion__IdPre__5BAD9CC8");
        });

        modelBuilder.Entity<Cuestionario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Cuestion__3214EC073EA70BA4");

            entity.Property(e => e.Estado).HasDefaultValue(true);
            entity.Property(e => e.FechaUsoInicio).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.Cuestionario)
                .HasForeignKey(d => d.IdArea)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Cuestiona__IdAre__5CA1C101");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.Cuestionario)
                .HasForeignKey(d => d.IdEstudio)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Cuestiona__IdEst__5D95E53A");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.Cuestionario)
                .HasForeignKey(d => d.IdMarca)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Cuestiona__IdMar__5E8A0973");
        });

        modelBuilder.Entity<Empresa>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Empresa__3214EC07FC7A074C");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Descripcion).HasMaxLength(500);
            entity.Property(e => e.Nombre).HasMaxLength(100);
        });

        modelBuilder.Entity<Encuesta>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Encuesta__3214EC070EFD132E");

            entity.HasIndex(e => e.IdHotAlert, "IX_Encuesta_IdHotAlert");

            entity.HasIndex(e => e.RealizadoPor, "IX_Encuesta_RealizadoPor");

            entity.HasIndex(e => e.IdAtencion, "UQ_Encuesta_Atencion").IsUnique();

            entity.Property(e => e.CsAsesor)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(12, 10)");
            entity.Property(e => e.CsEntregar)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(12, 10)");
            entity.Property(e => e.CsGeneral)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(12, 10)");
            entity.Property(e => e.RealizadoEn).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.IdAtencionNavigation).WithOne(p => p.Encuesta)
                .HasForeignKey<Encuesta>(d => d.IdAtencion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Encuesta__IdAten__5F7E2DAC");

            entity.HasOne(d => d.RealizadoPorNavigation).WithMany(p => p.Encuesta)
                .HasForeignKey(d => d.RealizadoPor)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Encuesta__Realiz__607251E5");
        });

        modelBuilder.Entity<EstadoAtencion>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__EstadoAt__3214EC07879C5FC6");

            entity.Property(e => e.Nombre).HasMaxLength(50);
        });

        modelBuilder.Entity<Estudio>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Estudio__3214EC076A833EDD");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Descripcion).HasMaxLength(500);
            entity.Property(e => e.Estado).HasDefaultValue(true);
            entity.Property(e => e.Nombre).HasMaxLength(100);
        });

        modelBuilder.Entity<HotAlert>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__HotAlert__3214EC07D8EC4383");

            entity.HasIndex(e => e.IdRespuesta, "IX_HotAlert_IdRespuesta");

            entity.HasOne(d => d.IdRespuestaNavigation).WithMany(p => p.HotAlert)
                .HasForeignKey(d => d.IdRespuesta)
                .HasConstraintName("FK__HotAlert__IdResp__6166761E");
        });

        modelBuilder.Entity<Indicador>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Indicado__3214EC07626D2E08");

            entity.Property(e => e.Nombre).HasMaxLength(50);
        });

        modelBuilder.Entity<KpiCsAsesor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiCsAse__3214EC07D88F424F");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiCsAsesor_Filtro");

            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiCsAsesor)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiCsAses__IdAre__625A9A57");

            entity.HasOne(d => d.IdAsesorNavigation).WithMany(p => p.KpiCsAsesor)
                .HasForeignKey(d => d.IdAsesor)
                .HasConstraintName("FK__KpiCsAses__IdAse__634EBE90");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiCsAsesor)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiCsAses__IdCon__6442E2C9");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiCsAsesor)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiCsAses__IdEst__65370702");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiCsAsesor)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiCsAsesor_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiCsAsesor)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiCsAses__IdMar__662B2B3B");
        });

        modelBuilder.Entity<KpiCsConcesionario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiCsCon__3214EC07018E4FC2");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiCsConcesionario_Filtro");

            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiCsConcesionario)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiCsConc__IdAre__671F4F74");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiCsConcesionario)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiCsConc__IdCon__681373AD");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiCsConcesionario)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiCsConc__IdEst__690797E6");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiCsConcesionario)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiCsConcesionario_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiCsConcesionario)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiCsConc__IdMar__69FBBC1F");
        });

        modelBuilder.Entity<KpiCsEntrega>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiCsEnt__3214EC074CE32773");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiCsEntrega_Filtro");

            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiCsEntrega)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiCsEntr__IdAre__6EC0713C");

            entity.HasOne(d => d.IdAsesorNavigation).WithMany(p => p.KpiCsEntrega)
                .HasForeignKey(d => d.IdAsesor)
                .HasConstraintName("FK__KpiCsEntr__IdAse__6AEFE058");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiCsEntrega)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiCsEntr__IdCon__6BE40491");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiCsEntrega)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiCsEntr__IdEst__6CD828CA");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiCsEntrega)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiCsEntrega_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiCsEntrega)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiCsEntr__IdMar__6DCC4D03");
        });

        modelBuilder.Entity<KpiCsIndicadorAsesor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiCsInd__3214EC07AE2C7367");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiCsIndicadorAsesor_Filtro");

            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiCsIndicadorAsesor)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiCsIndi__IdAre__6FB49575");

            entity.HasOne(d => d.IdAsesorNavigation).WithMany(p => p.KpiCsIndicadorAsesor)
                .HasForeignKey(d => d.IdAsesor)
                .HasConstraintName("FK__KpiCsIndi__IdAse__70A8B9AE");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiCsIndicadorAsesor)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiCsIndi__IdCon__719CDDE7");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiCsIndicadorAsesor)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiCsIndi__IdEst__72910220");

            entity.HasOne(d => d.IdIndicadorNavigation).WithMany(p => p.KpiCsIndicadorAsesor)
                .HasForeignKey(d => d.IdIndicador)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__KpiCsIndi__IdInd__73852659");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiCsIndicadorAsesor)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiCsIndicadorAsesor_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiCsIndicadorAsesor)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiCsIndi__IdMar__74794A92");
        });

        modelBuilder.Entity<KpiCsIndicadorConcesionario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiCsInd__3214EC077FAE8E1D");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiCsIndicadorConcesionario_Filtro");

            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiCsIndicadorConcesionario)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiCsIndi__IdAre__756D6ECB");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiCsIndicadorConcesionario)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiCsIndi__IdCon__76619304");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiCsIndicadorConcesionario)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiCsIndi__IdEst__7755B73D");

            entity.HasOne(d => d.IdIndicadorNavigation).WithMany(p => p.KpiCsIndicadorConcesionario)
                .HasForeignKey(d => d.IdIndicador)
                .HasConstraintName("FK__KpiCsIndi__IdInd__7849DB76");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiCsIndicadorConcesionario)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiCsIndicadorConcesionario_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiCsIndicadorConcesionario)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiCsIndi__IdMar__793DFFAF");
        });

        modelBuilder.Entity<KpiCsIndicadorEntrega>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiCsInd__3214EC074F744C1B");

            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiCsIndicadorEntrega)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiCsIndi__IdAre__7D0E9093");

            entity.HasOne(d => d.IdAsesorNavigation).WithMany(p => p.KpiCsIndicadorEntrega)
                .HasForeignKey(d => d.IdAsesor)
                .HasConstraintName("FK__KpiCsIndi__IdAse__7EF6D905");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiCsIndicadorEntrega)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiCsIndi__IdCon__7E02B4CC");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiCsIndicadorEntrega)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiCsIndi__IdEst__7C1A6C5A");

            entity.HasOne(d => d.IdIndicadorNavigation).WithMany(p => p.KpiCsIndicadorEntrega)
                .HasForeignKey(d => d.IdIndicador)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__KpiCsIndi__IdInd__7A3223E8");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiCsIndicadorEntrega)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiCsIndicadorEntrega_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiCsIndicadorEntrega)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiCsIndi__IdMar__7B264821");
        });

        modelBuilder.Entity<KpiNpsConcesionario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiNpsCo__3214EC07EAF55942");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiNpsConcesionario_Filtro");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiNpsConcesionario)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiNpsCon__IdAre__7FEAFD3E");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiNpsConcesionario)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiNpsCon__IdCon__00DF2177");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiNpsConcesionario)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiNpsCon__IdEst__01D345B0");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiNpsConcesionario)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiNpsConcesionario_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiNpsConcesionario)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiNpsCon__IdMar__02C769E9");
        });

        modelBuilder.Entity<KpiReporteAsesor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiRepor__3214EC07B00EECD7");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiReporteAsesor_Filtro");

            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiReporteAsesor)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiReport__IdAre__03BB8E22");

            entity.HasOne(d => d.IdAsesorNavigation).WithMany(p => p.KpiReporteAsesor)
                .HasForeignKey(d => d.IdAsesor)
                .HasConstraintName("FK__KpiReport__IdAse__04AFB25B");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiReporteAsesor)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiReport__IdCon__05A3D694");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiReporteAsesor)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiReport__IdEst__0697FACD");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiReporteAsesor)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiReporteAsesor_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiReporteAsesor)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiReport__IdMar__078C1F06");
        });

        modelBuilder.Entity<KpiReporteConcesionario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiRepor__3214EC07F2D2527F");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiReporteConcesionario_Filtro");

            entity.Property(e => e.CsAsesorCalculado).HasColumnType("decimal(12, 10)");
            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");
            entity.Property(e => e.CsEntregaCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiReporteConcesionario)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiReport__IdAre__0880433F");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiReporteConcesionario)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiReport__IdCon__09746778");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiReporteConcesionario)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiReport__IdEst__0A688BB1");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiReporteConcesionario)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiReporteConcesionario_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiReporteConcesionario)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiReport__IdMar__0B5CAFEA");

            entity.HasOne(d => d.IdRegionNavigation).WithMany(p => p.KpiReporteConcesionario)
                .HasForeignKey(d => d.IdRegion)
                .HasConstraintName("FK__KpiReport__IdReg__0C50D423");
        });

        modelBuilder.Entity<KpiReporteGeneral>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiRepor__3214EC0740D3FE06");

            entity.HasIndex(e => new { e.IdMarca, e.IdEstudio, e.IdArea, e.Anio, e.Mes }, "IX_KpiReporteGeneral_Filtro");

            entity.Property(e => e.CsAsesorCalculado).HasColumnType("decimal(12, 10)");
            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");
            entity.Property(e => e.CsEntregaCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.KpiReporteGeneral)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__KpiReport__IdAre__0D44F85C");

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.KpiReporteGeneral)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__KpiReport__IdCon__0E391C95");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.KpiReporteGeneral)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__KpiReport__IdEst__0F2D40CE");

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.KpiReporteGeneral)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK_KpiReporteGeneral_Localidad");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.KpiReporteGeneral)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__KpiReport__IdMar__10216507");

            entity.HasOne(d => d.IdRegionNavigation).WithMany(p => p.KpiReporteGeneral)
                .HasForeignKey(d => d.IdRegion)
                .HasConstraintName("FK__KpiReport__IdReg__11158940");
        });

        modelBuilder.Entity<KpiReporteIndicadorAsesor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiRepor__3214EC072E1EEEA5");

            entity.Property(e => e.CsCalculado).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdIndicadorNavigation).WithMany(p => p.KpiReporteIndicadorAsesor)
                .HasForeignKey(d => d.IdIndicador)
                .HasConstraintName("FK__KpiReport__IdInd__1209AD79");

            entity.HasOne(d => d.IdKpiReporteAsesorNavigation).WithMany(p => p.KpiReporteIndicadorAsesor)
                .HasForeignKey(d => d.IdKpiReporteAsesor)
                .HasConstraintName("FK__KpiReport__IdKpi__12FDD1B2");
        });

        modelBuilder.Entity<KpiReporteIndicadorConcesionario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiRepor__3214EC07FD9721D5");

            entity.Property(e => e.CsCalculated).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdIndicadorNavigation).WithMany(p => p.KpiReporteIndicadorConcesionario)
                .HasForeignKey(d => d.IdIndicador)
                .HasConstraintName("FK__KpiReport__IdInd__13F1F5EB");

            entity.HasOne(d => d.IdKpiReporteConcesionarioNavigation).WithMany(p => p.KpiReporteIndicadorConcesionario)
                .HasForeignKey(d => d.IdKpiReporteConcesionario)
                .HasConstraintName("FK__KpiReport__IdKpi__14E61A24");
        });

        modelBuilder.Entity<KpiReporteIndicadorGeneral>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__KpiRepor__3214EC078595F96F");

            entity.Property(e => e.CsCalculated).HasColumnType("decimal(12, 10)");

            entity.HasOne(d => d.IdIndicadorNavigation).WithMany(p => p.KpiReporteIndicadorGeneral)
                .HasForeignKey(d => d.IdIndicador)
                .HasConstraintName("FK__KpiReport__IdInd__15DA3E5D");

            entity.HasOne(d => d.IdKpiReporteGeneralNavigation).WithMany(p => p.KpiReporteIndicadorGeneral)
                .HasForeignKey(d => d.IdKpiReporteGeneral)
                .HasConstraintName("FK__KpiReport__IdKpi__16CE6296");
        });

        modelBuilder.Entity<Localidad>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Localida__3214EC0720CA9FD7");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Codigo).HasMaxLength(20);
            entity.Property(e => e.Nombre).HasMaxLength(50);

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.Localidad)
                .HasForeignKey(d => d.IdConcesionario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Localidad__IdCon__68D28DBC");

            entity.HasOne(d => d.IdRegionNavigation).WithMany(p => p.Localidad)
                .HasForeignKey(d => d.IdRegion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Localidad__IdReg__69C6B1F5");
        });

        modelBuilder.Entity<Marca>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Marca__3214EC0765D57D29");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Nombre).HasMaxLength(100);

            entity.HasOne(d => d.IdEmpresaNavigation).WithMany(p => p.Marca)
                .HasForeignKey(d => d.IdEmpresa)
                .HasConstraintName("FK__Marca__IdEmpresa__17C286CF");
        });

        modelBuilder.Entity<MarcaEstudio>(entity =>
        {
            entity.HasKey(e => new { e.IdMarca, e.IdEstudio }).HasName("PK__MarcaEst__00B51CB2612718C7");

            entity.HasOne(d => d.IdEstudioNavigation).WithMany(p => p.MarcaEstudio)
                .HasForeignKey(d => d.IdEstudio)
                .HasConstraintName("FK__MarcaEstu__IdEst__18B6AB08");

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.MarcaEstudio)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__MarcaEstu__IdMar__19AACF41");
        });

        modelBuilder.Entity<Menu>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Menu__3214EC07C28783B8");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Estado).HasDefaultValue(true);
            entity.Property(e => e.Icono).HasMaxLength(100);
            entity.Property(e => e.Nombre).HasMaxLength(50);
            entity.Property(e => e.Ruta).HasMaxLength(100);
        });

        modelBuilder.Entity<Pregunta>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Pregunta__3214EC07AB066CFE");

            entity.HasIndex(e => e.IdCuestionario, "IX_Pregunta_IdCuestionario");

            entity.HasIndex(e => e.IdIndicador, "IX_Pregunta_IdIndicador");

            entity.Property(e => e.Estado).HasDefaultValue(true);
            entity.Property(e => e.IdTipoPregunta).HasMaxLength(20);
            entity.Property(e => e.Numero).HasMaxLength(10);

            entity.HasOne(d => d.IdCuestionarioNavigation).WithMany(p => p.Pregunta)
                .HasForeignKey(d => d.IdCuestionario)
                .HasConstraintName("FK__Pregunta__IdCues__1C873BEC");

            entity.HasOne(d => d.IdIndicadorNavigation).WithMany(p => p.Pregunta)
                .HasForeignKey(d => d.IdIndicador)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK__Pregunta__IdIndi__1D7B6025");

            entity.HasOne(d => d.IdTipoPreguntaNavigation).WithMany(p => p.Pregunta)
                .HasForeignKey(d => d.IdTipoPregunta)
                .HasConstraintName("FK__Pregunta__IdTipo__1E6F845E");
        });

        modelBuilder.Entity<Region>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Region__3214EC071F5E6019");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Nombre).HasMaxLength(50);
        });

        modelBuilder.Entity<Respuesta>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Respuest__3214EC0787A19D5A");

            entity.HasIndex(e => e.EsNps, "IX_Respuesta_EsNPS").HasFilter("([EsNPS]=(1))");

            entity.HasIndex(e => e.IdEncuesta, "IX_Respuesta_IdEncuesta");

            entity.HasIndex(e => e.IdIndicador, "IX_Respuesta_IdIndicador");

            entity.Property(e => e.EsNps).HasColumnName("EsNPS");
            entity.Property(e => e.TipoCliente)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.TipoRespuesta).HasMaxLength(10);

            entity.HasOne(d => d.IdEncuestaNavigation).WithMany(p => p.Respuesta)
                .HasForeignKey(d => d.IdEncuesta)
                .HasConstraintName("FK__Respuesta__IdEnc__1F63A897");

            entity.HasOne(d => d.IdIndicadorNavigation).WithMany(p => p.Respuesta)
                .HasForeignKey(d => d.IdIndicador)
                .HasConstraintName("FK__Respuesta__IdInd__2057CCD0");

            entity.HasOne(d => d.IdPreguntaNavigation).WithMany(p => p.Respuesta)
                .HasForeignKey(d => d.IdPregunta)
                .HasConstraintName("FK__Respuesta__IdPre__214BF109");
        });

        modelBuilder.Entity<Rol>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Rol__3214EC076ADA928A");

            entity.HasIndex(e => e.Nombre, "UQ__Rol__75E3EFCF8ABA56A6").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Descripcion).HasMaxLength(500);
            entity.Property(e => e.Nombre).HasMaxLength(50);
        });

        modelBuilder.Entity<RolMenu>(entity =>
        {
            entity.HasKey(e => new { e.IdRol, e.IdMenu }).HasName("PK__RolMenu__2E9EB2C2D59A64F0");

            entity.HasOne(d => d.IdMenuNavigation).WithMany(p => p.RolMenu)
                .HasForeignKey(d => d.IdMenu)
                .HasConstraintName("FK__RolMenu__IdMenu__22401542");

            entity.HasOne(d => d.IdRolNavigation).WithMany(p => p.RolMenu)
                .HasForeignKey(d => d.IdRol)
                .HasConstraintName("FK__RolMenu__IdRol__2334397B");
        });

        modelBuilder.Entity<TipoPregunta>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__TipoPreg__3213E83F4077E19D");

            entity.Property(e => e.Id)
                .HasMaxLength(20)
                .HasColumnName("id");
            entity.Property(e => e.Nombre)
                .HasMaxLength(100)
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Usuario__3214EC0796B98D8E");

            entity.HasIndex(e => e.Correo, "IX_Usuario_Correo");

            entity.HasIndex(e => e.Correo, "UQ__Usuario__60695A196C3EA1B8").IsUnique();

            entity.HasIndex(e => e.NombreUsuario, "UQ__Usuario__6B0F5AE03B1E03F8").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.ApellidoMaterno).HasMaxLength(100);
            entity.Property(e => e.ApellidoPaterno).HasMaxLength(100);
            entity.Property(e => e.Contrasenia).HasMaxLength(255);
            entity.Property(e => e.Correo).HasMaxLength(255);
            entity.Property(e => e.Estado).HasDefaultValue(true);
            entity.Property(e => e.NombreUsuario).HasMaxLength(50);
            entity.Property(e => e.PrimerNombre).HasMaxLength(100);
            entity.Property(e => e.SegundoNombre).HasMaxLength(100);

            entity.HasOne(d => d.IdRolNavigation).WithMany(p => p.Usuario)
                .HasForeignKey(d => d.IdRol)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Usuario__IdRol__24285DB4");
        });

        modelBuilder.Entity<UsuarioArea>(entity =>
        {
            entity.HasKey(e => new { e.IdUsuario, e.IdArea }).HasName("PK__UsuarioA__E999AB8DB4DE263B");

            entity.Property(e => e.Asignado).HasDefaultValue(true);

            entity.HasOne(d => d.IdAreaNavigation).WithMany(p => p.UsuarioArea)
                .HasForeignKey(d => d.IdArea)
                .HasConstraintName("FK__UsuarioAr__IdAre__251C81ED");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.UsuarioArea)
                .HasForeignKey(d => d.IdUsuario)
                .HasConstraintName("FK__UsuarioAr__IdUsu__2610A626");
        });

        modelBuilder.Entity<UsuarioConcesionario>(entity =>
        {
            entity.HasKey(e => new { e.IdUsuario, e.IdConcesionario }).HasName("PK__UsuarioC__3FFB4BB2386387D2");

            entity.Property(e => e.Asignado).HasDefaultValue(true);

            entity.HasOne(d => d.IdConcesionarioNavigation).WithMany(p => p.UsuarioConcesionario)
                .HasForeignKey(d => d.IdConcesionario)
                .HasConstraintName("FK__UsuarioCo__IdCon__2704CA5F");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.UsuarioConcesionario)
                .HasForeignKey(d => d.IdUsuario)
                .HasConstraintName("FK__UsuarioCo__IdUsu__27F8EE98");
        });

        modelBuilder.Entity<UsuarioLocalidad>(entity =>
        {
            entity.HasKey(e => new { e.IdUsuario, e.IdLocalidad }).HasName("PK__UsuarioL__69118DF6D4275646");

            entity.Property(e => e.Asignado).HasDefaultValue(true);

            entity.HasOne(d => d.IdLocalidadNavigation).WithMany(p => p.UsuarioLocalidad)
                .HasForeignKey(d => d.IdLocalidad)
                .HasConstraintName("FK__UsuarioLo__IdLoc__0FEC5ADD");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.UsuarioLocalidad)
                .HasForeignKey(d => d.IdUsuario)
                .HasConstraintName("FK__UsuarioLo__IdUsu__0EF836A4");
        });

        modelBuilder.Entity<UsuarioMarca>(entity =>
        {
            entity.HasKey(e => new { e.IdUsuario, e.IdMarca }).HasName("PK__UsuarioM__3F62D51F8A831293");

            entity.Property(e => e.Asignado).HasDefaultValue(true);

            entity.HasOne(d => d.IdMarcaNavigation).WithMany(p => p.UsuarioMarca)
                .HasForeignKey(d => d.IdMarca)
                .HasConstraintName("FK__UsuarioMa__IdMar__28ED12D1");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.UsuarioMarca)
                .HasForeignKey(d => d.IdUsuario)
                .HasConstraintName("FK__UsuarioMa__IdUsu__29E1370A");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
