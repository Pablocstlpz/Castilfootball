namespace Backend_CSharp.Services;

//REGLAS DE PUNTUACIÓN
//las mismas que explica la página "Reglas de puntuación":
//+3 por acertar el marcador exacto, +1 por acertar el signo (1X2), 0 en otro caso
public static class Puntuacion
{
    public const int PuntosPleno = 3;
    public const int PuntosSigno = 1;

    public static int Calcular(int pronosticoHome, int pronosticoAway, int realHome, int realAway)
    {
        if (pronosticoHome == realHome && pronosticoAway == realAway)
        {
            return PuntosPleno;
        }

        //Math.Sign da 1 si gana el local, 0 si empatan y -1 si gana el visitante
        return Math.Sign(pronosticoHome - pronosticoAway) == Math.Sign(realHome - realAway)
            ? PuntosSigno
            : 0;
    }
}
