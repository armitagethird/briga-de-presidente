using UnityEngine;

namespace Jogo.Apresentacao
{
    /// <summary>Acompanha o monitor e descansa a placa de vídeo quando o jogo está atrás de outra janela.</summary>
    static class Quadros
    {
        const int SemFoco = 30;

        [RuntimeInitializeOnLoadMethod]
        static void Ligar()
        {
            Ajustar(true);
            Application.focusChanged += Ajustar;
        }

        static void Ajustar(bool comFoco)
        {
            QualitySettings.vSyncCount = comFoco ? 1 : 0;
            Application.targetFrameRate = comFoco ? -1 : SemFoco;
        }
    }
}
