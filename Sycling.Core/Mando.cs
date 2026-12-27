namespace Sycling.Core;

/// <summary>Lo que el jugador va tocando durante la carrera.</summary>
public sealed class Mando(Bicicleta bici)
{
    private readonly int[] _platos = bici.Platos.Order().ToArray();
    private readonly int[] _pinones = bici.Pinones.Order().ToArray();
    private int _plato = bici.Platos.Length - 1;   // se sale con el grande
    private int _pinon = bici.Pinones.Length / 2;

    public int Intensidad { get; private set; } = 4;
    public Postura Postura { get; set; } = Postura.Sentado;
    public Rebufo Rebufo { get; private set; }

    public Controles Controles => new(_platos[_plato], _pinones[_pinon], Intensidad, Postura, Rebufo);

    /// <summary>Pinon mas pequeno: se avanza mas en cada pedalada.</summary>
    public void MasDuro() => _pinon = Math.Max(0, _pinon - 1);
    public void MasSuave() => _pinon = Math.Min(_pinones.Length - 1, _pinon + 1);
    /// <summary>Se queda con la marcha que ya llevaba puesta.</summary>
    public void Adoptar(int plato, int pinon)
    {
        _plato = Math.Max(0, Array.IndexOf(_platos, plato));
        _pinon = Math.Max(0, Array.IndexOf(_pinones, pinon));
    }

    public void CambiarPlato() => _plato = (_plato + 1) % _platos.Length;
    public void Apretar(int pasos) => Intensidad = Math.Clamp(Intensidad + pasos, 1, 10);
    public void CambiarRebufo() => Rebufo = (Rebufo)(((int)Rebufo + 1) % 3);
}
