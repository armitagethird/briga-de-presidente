using System.Collections.Generic;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Dados;
using Jogo.Interface;
using Jogo.Mapa;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Jogo.Editor
{
    /// <summary>
    /// Gera a cena do tabuleiro a partir do arquivo do mapa. Pode ser rodado de novo sempre que o mapa mudar:
    /// tudo em Assets/Jogo/Gerado e a própria cena são refeitos.
    /// </summary>
    public static class MontadorDaCena
    {
        const string PastaGerada = "Assets/Jogo/Gerado";
        const float NivelDoMar = 0.03f;
        /// <summary>Provisório. O resto do jogo lê daqui, por Application.productName.</summary>
        const string NomeDoJogo = "Briga de Presidente";

        static readonly Color[] CoresDosJogadores =
        {
            new(0.78f, 0.07f, 0.05f), new(0.06f, 0.36f, 1.00f), new(0.92f, 0.70f, 0.03f),
            new(0.05f, 0.52f, 0.14f), new(0.62f, 0.64f, 0.68f), new(0.38f, 0.08f, 0.66f),
        };

        [MenuItem("Jogo/Montar mapa tradicional")]
        static void MontarTradicional()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Montar("tradicional");
        }

        public static void Montar(string arquivo)
        {
            if (TMP_Settings.instance == null) throw new System.InvalidOperationException("Importe antes: Window > TextMeshPro > Import TMP Essential Resources.");
            var arquivoDoMapa = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Jogo/Mapas/{arquivo}.json");
            var mapa = DefinicaoDeMapa.Ler(arquivoDoMapa.text);
            var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var contornos = mapa.territorios.Select(mapa.Contornos).ToArray();
            var area = mapa.Area;
            var distancias = MapaDeDistancias.Gerar(contornos, area, 4096);
            var (cor, relevo) = ImagemDeSatelite.Gerar(mapa, area, 4096);
            var (globoCor, globoDonos) = TexturaDoGlobo.Gerar(mapa, contornos, cor);
            EditorUtility.CompressTexture(distancias, TextureFormat.BC5, TextureCompressionQuality.Normal);
            cor.Compress(true);
            EditorUtility.CompressTexture(relevo, TextureFormat.BC5, TextureCompressionQuality.Normal);

            AssetDatabase.DeleteAsset($"{PastaGerada}/{arquivo}");
            if (!AssetDatabase.IsValidFolder(PastaGerada)) AssetDatabase.CreateFolder("Assets/Jogo", "Gerado");
            AssetDatabase.CreateFolder(PastaGerada, arquivo);
            if (!AssetDatabase.IsValidFolder("Assets/Jogo/Cenas")) AssetDatabase.CreateFolder("Assets/Jogo", "Cenas");
            var texturas = new Texturas(area, GuardarTextura(distancias, arquivo), GuardarTextura(cor, arquivo), GuardarTextura(relevo, arquivo));

            MontarOceano(mapa, texturas, arquivo);
            var pai = new GameObject("Territórios").transform;
            var suporte = Guardar(Miniaturas.Base(), arquivo);
            Mesh[] formas = { Guardar(Miniaturas.Soldado(), arquivo), Guardar(Miniaturas.Tanque(), arquivo), Guardar(Miniaturas.Aviao(), arquivo) };
            var materialDoNumero = Guardar(new Material(TMP_Settings.defaultFontAsset.material) { name = "numero" }, arquivo);
            materialDoNumero.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
            materialDoNumero.SetColor(ShaderUtilities.ID_FaceColor, new Color(0.98f, 0.95f, 0.88f, 1f));
            var territorios = new TerritorioVisual[mapa.territorios.Length];
            // Importa as centenas de arquivos de uma vez, e não um por um.
            AssetDatabase.StartAssetEditing();
            try
            {
                for (var i = 0; i < territorios.Length; i++)
                {
                    territorios[i] = MontarTerritorio(mapa, i, contornos[i], texturas, suporte, formas, materialDoNumero, pai, arquivo);
                    // Tropas de exemplo, para ver a cena no editor. A partida sorteia as dela.
                    territorios[i].Mostrar(CoresDosJogadores[i * 7 % 11 % CoresDosJogadores.Length], i % 6 == 2 ? 10 + i % 11 : 1 + i * 5 % 9);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            MontarLuz(arquivo);
            MontarCamera(area, arquivo);
            var painel = MontarPainel(GuardarTextura(globoCor, arquivo), GuardarTextura(globoDonos, arquivo), arquivo);
            var batalha = MontarBatalha(Object.FindFirstObjectByType<Enquadramento>(), formas[(int)Tropa.Soldado], arquivo);
            var manobra = new GameObject("Manobra").AddComponent<Manobra>();
            manobra.Configurar(batalha.GetComponentInChildren<Sons>());
            var retrato = Material("Jogo/Comandante", "comandante", arquivo);
            var comandantes = CoresDosJogadores.Select((_, i) =>
            {
                var comandante = new GameObject($"Comandante {i + 1}").AddComponent<ComandanteVisual>();
                comandante.Configurar(retrato);
                return comandante;
            }).ToArray();
            var mesa = new GameObject("Mesa").AddComponent<Mesa>();
            mesa.Configurar(territorios, painel, batalha, manobra, comandantes, MontarMundoVivo(arquivo));
            new GameObject("Principal").AddComponent<Principal>().Configurar(arquivoDoMapa, CoresDosJogadores, painel, mesa);
            EditorSceneManager.SaveScene(cena, $"Assets/Jogo/Cenas/{arquivo}.unity");
            // Em rede, minimizar o jogo de quem criou a sala não pode parar a partida dos outros.
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.productName = NomeDoJogo;
            // Duas janelas abertas gravariam uma por cima da partida da outra.
            PlayerSettings.forceSingleInstance = true;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene($"Assets/Jogo/Cenas/{arquivo}.unity", true) };
            AssetDatabase.SaveAssets();
        }

        readonly struct Texturas
        {
            readonly Rect area;
            readonly Texture2D distancias, satelite, relevo;

            public Texturas(Rect area, Texture2D distancias, Texture2D satelite, Texture2D relevo) =>
                (this.area, this.distancias, this.satelite, this.relevo) = (area, distancias, satelite, relevo);

            public void Aplicar(Material material)
            {
                material.SetTexture("_Distancias", distancias);
                material.SetVector("_Area", new Vector4(area.xMin, area.yMin, area.width, area.height));
                material.SetFloat("_Alcance", MapaDeDistancias.Alcance);
                if (!material.HasTexture("_Satelite")) return;
                material.SetTexture("_Satelite", satelite);
                material.SetTexture("_Relevo", relevo);
            }
        }

        static TerritorioVisual MontarTerritorio(DefinicaoDeMapa mapa, int indice, List<Vector2>[] contornos, Texturas texturas,
            Mesh suporte, Mesh[] formas, Material materialDoNumero, Transform pai, string arquivo)
        {
            var definicao = mapa.territorios[indice];
            var raiz = new GameObject(definicao.nome);
            raiz.transform.SetParent(pai);
            var material = Material("Jogo/Territorio", definicao.id, arquivo);
            texturas.Aplicar(material);
            for (var parte = 0; parte < contornos.Length; parte++)
            {
                var malha = GeradorDePeca.Gerar(contornos[parte], ParametrosDaPeca.Padrao);
                mapa.Curvatura.Dobrar(malha);
                malha.name = $"{definicao.id}-{parte}";
                Objeto(malha.name, Guardar(malha, arquivo), material, raiz.transform).gameObject.AddComponent<MeshCollider>();
            }

            var lugar = mapa.LugarDaTropa(definicao);
            var temPorto = mapa.TemPorto(definicao);
            material.SetVector("_Apoio", new Vector4(lugar.x, lugar.y));
            var pintura = Material("Jogo/Miniatura", definicao.id + "-tropa", arquivo);
            var tropa = new GameObject("Tropa").transform;
            tropa.SetParent(raiz.transform, false);
            var apoio = mapa.Curvatura.Apoiar(lugar, temPorto ? NivelDoMar : ParametrosDaPeca.Padrao.Altura);
            tropa.SetLocalPositionAndRotation(apoio.position, apoio.rotation);
            tropa.localScale = Vector3.one * Miniaturas.Escala;
            Objeto("Base", suporte, pintura, tropa);
            var peca = Objeto("Peça", formas[0], pintura, tropa);
            peca.transform.localPosition = Miniaturas.LugarDaPeca;
            // Deixa clicar na peça também, que em alguns países fica no mar.
            var toque = tropa.gameObject.AddComponent<BoxCollider>();
            toque.center = new Vector3(0f, 0.16f, -0.05f);
            toque.size = new Vector3(0.62f, 0.32f, 0.72f);
            if (temPorto) MontarPonte(mapa.Curvatura, lugar, contornos, pintura, raiz.transform, arquivo);

            var numero = new GameObject("Número").AddComponent<TextMeshPro>();
            numero.transform.SetParent(tropa, false);
            numero.transform.SetLocalPositionAndRotation(Miniaturas.LugarDoNumero, Miniaturas.GiroDaPlaca * Quaternion.Euler(90f, 0f, 0f));
            numero.rectTransform.sizeDelta = new Vector2(0.48f, 0.45f);
            numero.textWrappingMode = TextWrappingModes.NoWrap;
            numero.enableAutoSizing = true;
            numero.fontSizeMin = 2f;
            numero.fontSizeMax = 3.7f;
            numero.alignment = TextAlignmentOptions.Center;
            numero.fontStyle = FontStyles.Bold;
            numero.color = Color.white;
            numero.fontSharedMaterial = materialDoNumero;

            var visual = raiz.AddComponent<TerritorioVisual>();
            visual.Configurar(definicao.id, material, pintura, peca.GetComponent<MeshFilter>(), formas, numero);
            return visual;
        }

        static void MontarPonte(Curvatura curvatura, Vector2 porto, List<Vector2>[] contornos, Material pintura, Transform pai, string arquivo)
        {
            var costa = contornos.SelectMany(c => c).OrderBy(ponto => (ponto - porto).sqrMagnitude).First();
            var inicio = curvatura.Apoiar(porto, NivelDoMar + 0.012f).position;
            var direcao = curvatura.Apoiar(costa, NivelDoMar + 0.012f).position - inicio;
            var malha = Miniaturas.Ponte(direcao.magnitude);
            var ponte = Objeto("Ponte", Guardar(malha, arquivo), pintura, pai);
            ponte.transform.SetLocalPositionAndRotation(inicio, Quaternion.LookRotation(direcao));
        }

        static void MontarOceano(DefinicaoDeMapa mapa, Texturas texturas, string arquivo)
        {
            var pai = new GameObject("Oceano").transform;
            var mar = Material("Jogo/Mar", "mar", arquivo);
            texturas.Aplicar(mar);
            var agua = Objeto("Mar", Guardar(MalhaDoMar.Gerar(mapa, NivelDoMar), arquivo), mar, pai);
            agua.shadowCastingMode = ShadowCastingMode.Off;

            var tracejado = Material("Jogo/Rota", "rotas", arquivo);
            texturas.Aplicar(tracejado);
            var fitas = RotasMaritimas.Gerar(mapa, NivelDoMar + 0.015f);
            mapa.Curvatura.Dobrar(fitas);
            var rotas = Objeto("Rotas", Guardar(fitas, arquivo), tracejado, pai);
            rotas.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Painel MontarPainel(Texture2D globoCor, Texture2D globoDonos, string arquivo)
        {
            const string pasta = "Assets/Jogo/Interface/";
            var ajustes = ScriptableObject.CreateInstance<PanelSettings>();
            ajustes.name = "Painel";
            ajustes.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(pasta + "Tema.tss");
            ajustes.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ajustes.referenceResolution = new Vector2Int(1920, 1080);
            // Nunca encolhe abaixo da referência: num monitor 4:3 o painel inteiro diminui, em vez de se espremer.
            ajustes.screenMatchMode = PanelScreenMatchMode.Expand;
            var documento = new GameObject("Painel").AddComponent<UIDocument>();
            documento.panelSettings = Guardar(ajustes, arquivo);
            documento.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(pasta + "Painel.uxml");
            var globo = Material("Jogo/Globo", "globo", arquivo);
            globo.SetTexture("_Terra", globoCor);
            globo.SetTexture("_Donos", globoDonos);
            var painel = documento.gameObject.AddComponent<Painel>();
            painel.Configurar(globo);
            return painel;
        }

        static Batalha MontarBatalha(Enquadramento enquadramento, Mesh soldado, string arquivo)
        {
            var batalha = new GameObject("Batalha").AddComponent<Batalha>();
            var pintura = Material("Jogo/Miniatura", "batalha", arquivo);
            var mao = new GameObject("Dados").AddComponent<MaoDeDados>();
            mao.transform.SetParent(batalha.transform, false);
            mao.Configurar(Guardar(Miniaturas.Dado(), arquivo), pintura);
            var seta = new GameObject("Seta").AddComponent<SetaDeAtaque>();
            seta.transform.SetParent(batalha.transform, false);
            seta.GetComponent<MeshRenderer>().sharedMaterial = pintura;
            var sons = new GameObject("Sons").AddComponent<Sons>();
            sons.transform.SetParent(batalha.transform, false);
            sons.GetComponent<AudioSource>().playOnAwake = false;
            batalha.Configurar(NivelDoMar, mao, seta, sons, enquadramento, soldado, pintura);
            return batalha;
        }

        static MundoVivo MontarMundoVivo(string arquivo)
        {
            var mundo = new GameObject("Mundo vivo").AddComponent<MundoVivo>();
            var quadro = Guardar(MalhasDoMundo.Quadro(), arquivo);
            mundo.Configurar(NivelDoMar, new MundoVivo.Recursos
            {
                Navio = Guardar(MalhasDoMundo.Navio(), arquivo), Submarino = Guardar(MalhasDoMundo.Submarino(), arquivo),
                Baleia = Guardar(Colorir("Baleia", Quaternion.Euler(-90f, 0f, 0f), 0.68f), arquivo), Colorido = Colorido(),
                Cratera = Guardar(MalhasDoMundo.Cratera(), arquivo),
                Raio = Guardar(MalhasDoMundo.Raio(), arquivo), Gaivotas = Guardar(MalhasDoMundo.Gaivotas(), arquivo), Quadro = quadro,
                Casco = Pintado("casco", new Color(0.40f, 0.36f, 0.29f)), Chumbo = Pintado("chumbo", new Color(0.17f, 0.21f, 0.23f)), Rocha = Pintado("rocha", new Color(0.13f, 0.12f, 0.11f)),
                Faisca = Pintado("faisca", new Color(0.70f, 0.85f, 1f), 5f), Pena = Material("Jogo/Gaivota", "gaivotas", arquivo), Rastro = Material("Jogo/Rastro", "rastro", arquivo),
                Nuvem = Material("Jogo/Nuvem", "nuvem", arquivo), Sombra = Vapor("sombra", new Color(0.004f, 0.010f, 0.030f, 0.20f)),
                Tempestade = Trovoada(), Fumaca = Material("Jogo/Fumaca", "fumaca", arquivo), Esguicho = Jato(),
            }, MontarCeu());
            return mundo;

            CeuVivo MontarCeu()
            {
                var ceu = mundo.gameObject.AddComponent<CeuVivo>();
                ceu.Configurar(NivelDoMar, new CeuVivo.Recursos
                {
                    Comercial = Guardar(MalhasDoCeu.Comercial(), arquivo), Jato = Guardar(MalhasDoCeu.Jato(), arquivo), FogoDoJato = Guardar(MalhasDoCeu.FogoDoJato(), arquivo),
                    Cargueiro = Guardar(MalhasDoCeu.Cargueiro(), arquivo), Paraquedas = Guardar(MalhasDoCeu.Paraquedas(), arquivo), Caixote = Guardar(MalhasDoCeu.Caixote(), arquivo),
                    Balao = Guardar(MalhasDoCeu.Balao(), arquivo), Quadro = quadro,
                    // Cores que nenhum jogador tem, para ninguém achar que o avião é tropa.
                    Companhias = new[] { Pintado("companhia laranja", new Color(0.85f, 0.26f, 0.03f)), Pintado("companhia petroleo", new Color(0.02f, 0.26f, 0.30f)), Pintado("companhia vinho", new Color(0.30f, 0.03f, 0.10f)) },
                    Grafite = Pintado("grafite", new Color(0.055f, 0.065f, 0.085f)), Fogo = Pintado("fogo", new Color(1f, 0.38f, 0.10f), 5f), Verde = Pintado("cargueiro", new Color(0.13f, 0.17f, 0.08f)),
                    Lona = Pintado("lona", new Color(0.80f, 0.24f, 0.04f)), Listrado = Pintado("balao", new Color(0.80f, 0.20f, 0.05f)), Esteira = Material("Jogo/Esteira", "esteira", arquivo),
                });
                return ceu;
            }

            Material Pintado(string nome, Color cor, float aceso = 0f)
            {
                var material = Material("Jogo/Miniatura", nome, arquivo);
                material.SetColor("_Cor", cor);
                material.SetFloat("_Aceso", aceso);
                return material;
            }

            Material Colorido()
            {
                const string caminho = "Universal Render Pipeline/Particles/Simple Lit";
                var material = Material(caminho, "colorido", arquivo);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Cull", (float)CullMode.Off);
                return material;
            }

            Material Vapor(string nome, Color cor)
            {
                var material = Material("Jogo/Nuvem", nome, arquivo);
                material.SetColor("_Cor", cor);
                return material;
            }

            Material Trovoada()
            {
                var material = Vapor("tempestade", new Color(0.030f, 0.038f, 0.055f, 0.80f));
                material.SetFloat("_Cobertura", 0.05f);
                material.SetFloat("_Maciez", 0.30f);
                material.SetFloat("_Escala", 2.2f);
                material.SetVector("_Semente", new Vector4(5.3f, 2.7f));
                return material;
            }

            Material Jato()
            {
                var material = Material("Jogo/Fumaca", "esguicho", arquivo);
                material.SetColor("_Cor", new Color(0.50f, 0.64f, 0.68f, 0.75f));
                material.SetFloat("_Raiz", 0.06f);
                material.SetFloat("_Topo", 0.36f);
                material.SetFloat("_Vento", 0f);
                material.SetFloat("_Subida", 1.6f);
                return material;
            }
        }

        /// <summary>Junta um modelo baixado numa malha só, centrada, com o maior lado do tamanho pedido e a cor de cada material no vértice.</summary>
        static Mesh Colorir(string modelo, Quaternion giro, float tamanho)
        {
            var original = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Jogo/Modelos/{modelo}.obj");
            List<Vector3> vertices = new(), normais = new();
            var cores = new List<Color>();
            foreach (var parte in original.GetComponentsInChildren<MeshRenderer>())
            {
                var malha = parte.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] pontos = malha.vertices, retas = malha.normals;
                for (var i = 0; i < malha.subMeshCount; i++)
                    foreach (var indice in malha.GetTriangles(i))
                    {
                        vertices.Add(giro * parte.transform.localToWorldMatrix.MultiplyPoint3x4(pontos[indice]));
                        normais.Add(giro * parte.transform.localToWorldMatrix.MultiplyVector(retas[indice]).normalized);
                        cores.Add(parte.sharedMaterials[i].color.linear);
                    }
            }
            var caixa = GeometryUtility.CalculateBounds(vertices.ToArray(), Matrix4x4.identity);
            var escala = tamanho / Mathf.Max(caixa.size.x, caixa.size.y, caixa.size.z);
            var junta = new Mesh { name = modelo };
            junta.SetVertices(vertices.Select(v => (v - caixa.center) * escala).ToList());
            junta.SetNormals(normais);
            junta.SetColors(cores);
            junta.SetTriangles(Enumerable.Range(0, vertices.Count).ToArray(), 0);
            junta.Optimize();
            return junta;
        }

        static void MontarLuz(string arquivo)
        {
            var sol = new GameObject("Sol").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.useColorTemperature = true;
            sol.colorTemperature = 5600f;
            sol.intensity = 2.6f;
            sol.shadows = LightShadows.Soft;
            sol.shadowStrength = 0.85f;
            sol.transform.rotation = Quaternion.Euler(42f, -48f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.40f, 0.48f, 0.64f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.27f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.10f, 0.16f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = Guardar(Ceu(), arquivo);
            RenderSettings.sun = sol;
        }

        /// <summary>Céu escuro com um clarão frio e largo: é o que dá o brilho da água.</summary>
        static Cubemap Ceu()
        {
            const int lado = 128;
            var cubo = new Cubemap(lado, TextureFormat.RGBAHalf, true) { name = "Ceu" };
            for (var face = 0; face < 6; face++)
            {
                var cores = new Color[lado * lado];
                for (var y = 0; y < lado; y++)
                    for (var x = 0; x < lado; x++)
                    {
                        float u = (x + 0.5f) / lado * 2f - 1f, v = (y + 0.5f) / lado * 2f - 1f;
                        var d = (CubemapFace)face switch
                        {
                            CubemapFace.PositiveX => new Vector3(1f, -v, -u), CubemapFace.NegativeX => new Vector3(-1f, -v, u),
                            CubemapFace.PositiveY => new Vector3(u, 1f, v), CubemapFace.NegativeY => new Vector3(u, -1f, -v),
                            CubemapFace.PositiveZ => new Vector3(u, -v, 1f), _ => new Vector3(-u, -v, -1f),
                        };
                        d.Normalize();
                        var cor = Color.Lerp(new Color(0.01f, 0.02f, 0.05f), new Color(0.07f, 0.13f, 0.26f), Mathf.Clamp01(d.y * 0.5f + 0.5f));
                        cor += new Color(0.55f, 0.75f, 1.05f) * Clarao(d, new Vector3(-0.45f, 0.5f, 0.75f), 0.55f);
                        cores[y * lado + x] = cor;
                    }
                cubo.SetPixels(cores, (CubemapFace)face);
            }
            cubo.Apply(true);
            cubo.SmoothEdges();
            return cubo;

            static float Clarao(Vector3 d, Vector3 centro, float tamanho) =>
                Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(tamanho * 0.2f, tamanho * 1.8f, Vector3.Distance(d, centro.normalized)));
        }

        static void MontarCamera(Rect area, string arquivo)
        {
            var camera = new GameObject("Câmera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            // A mesma cor do véu no fim do mar (_Atmosfera), que já está em linear.
            camera.backgroundColor = new Color(0.080f, 0.210f, 0.360f).gamma;
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 120f;
            camera.gameObject.AddComponent<Enquadramento>().Configurar(area);
            var dados = camera.GetUniversalAdditionalCameraData();
            dados.renderPostProcessing = true;
            dados.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            dados.antialiasingQuality = AntialiasingQuality.High;

            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            perfil.name = "PosProcessamento";
            Guardar(perfil, arquivo);
            Efeito<Tonemapping>(e => e.mode.Override(TonemappingMode.ACES));
            Efeito<Bloom>(e => { e.threshold.Override(1.05f); e.intensity.Override(0.45f); e.scatter.Override(0.65f); e.highQualityFiltering.Override(true); });
            Efeito<ColorAdjustments>(e => { e.postExposure.Override(0.35f); e.contrast.Override(8f); e.saturation.Override(10f); });
            Efeito<Vignette>(e => { e.intensity.Override(0.3f); e.smoothness.Override(0.55f); });
            var volume = new GameObject("Pós-processamento").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = perfil;

            void Efeito<T>(System.Action<T> ajustar) where T : VolumeComponent
            {
                var efeito = perfil.Add<T>();
                efeito.name = typeof(T).Name;
                ajustar(efeito);
                AssetDatabase.AddObjectToAsset(efeito, perfil);
            }
        }

        static MeshRenderer Objeto(string nome, Mesh malha, Material material, Transform pai)
        {
            var objeto = new GameObject(nome);
            objeto.transform.SetParent(pai, false);
            objeto.AddComponent<MeshFilter>().sharedMesh = malha;
            var desenho = objeto.AddComponent<MeshRenderer>();
            desenho.sharedMaterial = material;
            return desenho;
        }

        static Material Material(string shader, string nome, string arquivo) =>
            Guardar(new Material(Shader.Find(shader)) { name = nome }, arquivo);

        /// <summary>Guarda a textura sem a cópia para leitura, que só ocuparia memória durante o jogo.</summary>
        static Texture2D GuardarTextura(Texture2D textura, string arquivo)
        {
            Guardar(textura, arquivo);
            var dados = new SerializedObject(textura);
            dados.FindProperty("m_IsReadable").boolValue = false;
            dados.ApplyModifiedPropertiesWithoutUndo();
            return textura;
        }

        static T Guardar<T>(T recurso, string arquivo) where T : Object
        {
            var extensao = recurso is Material ? "mat" : recurso is Cubemap ? "cubemap" : "asset";
            AssetDatabase.CreateAsset(recurso, AssetDatabase.GenerateUniqueAssetPath($"{PastaGerada}/{arquivo}/{recurso.name}.{extensao}"));
            return recurso;
        }
    }
}
