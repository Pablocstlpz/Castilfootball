using Backend_CSharp.Services;

namespace BackendCSharp.Tests;

// las reglas de la página "Reglas de puntuación": +3 pleno, +1 signo, 0 en otro caso
public class PuntuacionTests
{
    [Theory]
    [InlineData(2, 1, 2, 1, 3)] // pleno
    [InlineData(0, 0, 0, 0, 3)] // pleno en empate
    [InlineData(2, 1, 1, 0, 1)] // gana el local, sin acertar el marcador
    [InlineData(1, 1, 2, 2, 1)] // empate, sin acertar el marcador
    [InlineData(0, 2, 1, 3, 1)] // gana el visitante
    [InlineData(2, 1, 1, 1, 0)] // dijo local y fue empate
    [InlineData(1, 1, 0, 2, 0)] // dijo empate y ganó el visitante
    [InlineData(0, 1, 1, 0, 0)] // signo contrario
    public void Calcula_los_puntos_de_un_pronostico(int pronHome, int pronAway, int realHome, int realAway, int esperados)
    {
        Assert.Equal(esperados, Puntuacion.Calcular(pronHome, pronAway, realHome, realAway));
    }

    [Theory]
    [InlineData("TIMED", 60, true)]
    [InlineData("SCHEDULED", 60, true)]
    [InlineData("TIMED", -1, false)]     // la hora ya ha pasado aunque la API no lo haya actualizado
    [InlineData("IN_PLAY", 60, false)]
    [InlineData("PAUSED", 60, false)]
    [InlineData("FINISHED", 60, false)]
    [InlineData("POSTPONED", 60, false)]
    public void Solo_admite_pronosticos_si_el_partido_no_ha_empezado(string estado, int minutosHastaInicio, bool esperado)
    {
        var ahora = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);
        var partido = new EstadoPartido(1, ahora.AddMinutes(minutosHastaInicio), estado);

        Assert.Equal(esperado, FootballDataService.AdmitePronosticos(partido, ahora));
    }
}
