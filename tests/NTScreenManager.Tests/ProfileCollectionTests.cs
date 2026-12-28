using NTScreenManager.Core.Profiles;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public class ProfileCollectionTests
{
    private static readonly IReadOnlyList<ProfileMonitor> One = ProfileCapture.FromSnapshot(SyntheticSnapshot.Create(1, 1));
    private static readonly IReadOnlyList<ProfileMonitor> Two = ProfileCapture.FromSnapshot(SyntheticSnapshot.Create(2, 2));

    private static ProfileCollection Confirmed(params string[] names) =>
        new(names.Select(name => new DisplayProfile(Guid.NewGuid(), name, One, Confirmed: true)));

    private static string[] Names(ProfileCollection profiles) => profiles.Items.Select(p => p.Name).ToArray();

    [Theory]
    [InlineData("Trabajo")]
    [InlineData("TRABAJO")]
    [InlineData("  trabajo ")]
    [InlineData("")]
    [InlineData("   ")]
    public void Rechaza_nombres_repetidos_o_vacios(string name)
    {
        var profiles = Confirmed("Trabajo", "Juegos");

        Assert.Throws<ProfileException>(() => profiles.Add(name, One));
        Assert.Throws<ProfileException>(() => profiles.Rename(profiles.Items[1].Id, name));
        Assert.Equal(["Trabajo", "Juegos"], Names(profiles));
    }

    [Fact]
    public void Renombrar_permite_cambiar_solo_las_mayusculas_y_conserva_la_confirmacion()
    {
        var profiles = Confirmed("trabajo");

        profiles.Rename(profiles.Items[0].Id, "Trabajo");

        Assert.Equal(["Trabajo"], Names(profiles));
        Assert.True(profiles.Items[0].Confirmed);
    }

    [Fact]
    public void Duplicar_crea_copias_con_nombre_libre_detras_del_original()
    {
        var profiles = Confirmed("Trabajo", "Juegos");
        var original = profiles.Items[0];

        profiles.Duplicate(original.Id);
        var second = profiles.Duplicate(original.Id);

        Assert.Equal(["Trabajo", "Trabajo (copia 2)", "Trabajo (copia)", "Juegos"], Names(profiles));
        Assert.NotEqual(original.Id, second.Id);
        Assert.Equal(original.Monitors, second.Monitors);
        Assert.False(second.Confirmed);
    }

    [Theory]
    [InlineData(0, 2, "B", "C", "A")]
    [InlineData(2, 0, "C", "A", "B")]
    [InlineData(1, 1, "A", "B", "C")]
    public void Reordenar_deja_el_perfil_en_la_posicion_pedida(int from, int to, params string[] expected)
    {
        var profiles = Confirmed("A", "B", "C");

        profiles.Move(profiles.Items[from].Id, to);

        Assert.Equal(expected, Names(profiles));
    }

    [Fact]
    public void Sobrescribir_cambia_los_monitores_y_obliga_a_confirmar_de_nuevo()
    {
        var profiles = Confirmed("Trabajo");
        var id = profiles.Items[0].Id;

        profiles.Overwrite(id, Two);

        Assert.Equal(new DisplayProfile(id, "Trabajo", Two, Confirmed: false), Assert.Single(profiles.Items));
    }

    [Fact]
    public void Borrar_quita_solo_ese_perfil_y_repetirlo_da_un_error_claro()
    {
        var profiles = Confirmed("A", "B");
        var id = profiles.Items[0].Id;

        profiles.Delete(id);

        Assert.Equal(["B"], Names(profiles));
        Assert.Throws<ProfileException>(() => profiles.Delete(id));
    }

    [Fact]
    public void No_admite_perfiles_sin_monitores()
    {
        var profiles = Confirmed("A");

        Assert.Throws<ProfileException>(() => profiles.Add("B", []));
        Assert.Throws<ProfileException>(() => profiles.Overwrite(profiles.Items[0].Id, []));
    }

    [Fact]
    public void Confirmar_se_ignora_si_el_perfil_cambio_o_se_borro_mientras_tanto()
    {
        var profiles = new ProfileCollection();
        var id = profiles.Add("A", One).Id;

        profiles.Confirm(id, Two);
        profiles.Confirm(Guid.NewGuid(), One);
        Assert.False(profiles.Items[0].Confirmed);

        profiles.Confirm(id, One);
        Assert.True(profiles.Items[0].Confirmed);
    }
}
