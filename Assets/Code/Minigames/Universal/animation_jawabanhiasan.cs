using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UniversalAnswerAnimation : MonoBehaviour
{
    // ============================================================
    // SYNC DENGAN ANIMATION TEKS JAWABAN
    // Semua animasi jawaban baru mulai tepat saat SECOND OBJECT
    // pada UniversalUIAnimator mulai.
    // ============================================================

    [Header("SYNC DENGAN ANIMATION TEKS JAWABAN")]

    [SerializeField]
    [Tooltip("Jika ON, semua animasi di script ini menunggu SECOND OBJECT dari Animation Teks Jawaban.")]
    private bool syncWithSecondObject = true;

    [SerializeField]
    [Tooltip("Animation Teks Jawaban untuk kondisi BENAR / Text Right.")]
    private UniversalUIAnimator textRightAnimator;

    [SerializeField]
    [Tooltip("Animation Teks Jawaban untuk kondisi SALAH / Text Wrong.")]
    private UniversalUIAnimator textWrongAnimator;

    [SerializeField]
    [Tooltip("Nama object yang dipilih untuk Text Right. Hanya informasi.")]
    private string textRightAnimatorInfo = "NO OBJECT SELECTED";

    [SerializeField]
    [Tooltip("Nama object yang dipilih untuk Text Wrong. Hanya informasi.")]
    private string textWrongAnimatorInfo = "NO OBJECT SELECTED";

    private bool waitingForSecondObject = false;
    private bool animationTriggeredThisCycle = false;
    // ============================================================
    // TTD WAVE
    // 1 OBJECT
    // ============================================================

    [Header("════════════════════════════════════════════")]
    [Header("TTD WAVE")]
    [Header("════════════════════════════════════════════")]

    [SerializeField]
    private bool enableTTDWave = true;

    [SerializeField]
    private GameObject ttdWaveObject;

    [Header("TTD WAVE OBJECT")]
    [SerializeField]
    private string ttdWaveObjectInfo = "NO OBJECT SELECTED";

    [Header("TTD WAVE REVEAL")]
    [SerializeField]
    [Min(0f)]
    private float ttdRevealDuration = 3f;

    [SerializeField]
    [Min(0f)]
    private float ttdRevealDelay = 0f;


    // ============================================================
    // POLKADOT
    // 1 OBJECT
    // ============================================================

    [Header("════════════════════════════════════════════")]
    [Header("POLKADOT")]
    [Header("════════════════════════════════════════════")]

    [SerializeField]
    private bool enablePolkadot = true;

    [SerializeField]
    private GameObject polkadotObject;

    [Header("POLKADOT OBJECT")]
    [SerializeField]
    private string polkadotObjectInfo = "NO OBJECT SELECTED";

    [Header("POLKADOT FADE")]
    [SerializeField]
    [Min(0.01f)]
    private float polkadotFadeDuration = 0.5f;


    // ============================================================
    // TULISAN STATIS
    // 4 OBJECT
    // ============================================================

    [Header("════════════════════════════════════════════")]
    [Header("TULISAN STATIS")]
    [Header("════════════════════════════════════════════")]

    [SerializeField]
    private bool enableTulisanStatis = true;


    [Header("TULISAN STATIS - OBJECT 1")]

    [SerializeField]
    private GameObject tulisanStatisObject1;

    [SerializeField]
    private string tulisanStatisObject1Info =
        "NO OBJECT SELECTED";


    [Header("TULISAN STATIS - OBJECT 2")]

    [SerializeField]
    private GameObject tulisanStatisObject2;

    [SerializeField]
    private string tulisanStatisObject2Info =
        "NO OBJECT SELECTED";


    [Header("TULISAN STATIS - OBJECT 3")]

    [SerializeField]
    private GameObject tulisanStatisObject3;

    [SerializeField]
    private string tulisanStatisObject3Info =
        "NO OBJECT SELECTED";


    [Header("TULISAN STATIS - OBJECT 4")]

    [SerializeField]
    private GameObject tulisanStatisObject4;

    [SerializeField]
    private string tulisanStatisObject4Info =
        "NO OBJECT SELECTED";


    [Header("TULISAN STATIS FADE")]

    [SerializeField]
    [Min(0.01f)]
    private float tulisanStatisFadeDuration = 0.5f;


    // ============================================================
    // GESER POSISI
    // 1 OBJECT
    // ============================================================

    [Header("════════════════════════════════════════════")]
    [Header("GESER POSISI")]
    [Header("════════════════════════════════════════════")]

    [SerializeField]
    private bool enableGeserPosisi = true;

    [SerializeField]
    private GameObject geserPosisiObject;


    [Header("GESER POSISI OBJECT")]

    [SerializeField]
    private string geserPosisiObjectInfo =
        "NO OBJECT SELECTED";


    [Header("GESER POSISI SETTINGS")]

    [SerializeField]
    private Vector2 geserStartPosition =
        new Vector2(1307.5f, -214f);

    [SerializeField]
    private Vector2 geserTargetPosition =
        new Vector2(107.5f, -214f);

    [SerializeField]
    [Min(0f)]
    private float geserDuration = 2f;


    // ============================================================
    // GLITTER / SHINE
    //
    // HANYA UNTUK TTD WAVE DAN POLKADOT
    // ============================================================

    [Header("════════════════════════════════════════════")]
    [Header("GLITTER / SHINE")]
    [Header("════════════════════════════════════════════")]

    [SerializeField]
    private bool enableGlitter = true;

    [SerializeField]
    private bool loopGlitter = true;

    [SerializeField]
    [Min(0.01f)]
    private float glitterSpeed = 1.4f;

    [SerializeField]
    [Range(0.01f, 0.5f)]
    private float glitterWidth = 0.10f;

    [SerializeField]
    [Range(0f, 3f)]
    private float glitterStrength = 1.5f;

    [SerializeField]
    [Range(0.01f, 0.8f)]
    private float glitterSoftWidth = 0.25f;

    [SerializeField]
    [Range(0f, 3f)]
    private float sparkleStrength = 1f;

    [SerializeField]
    private Color glitterColor = Color.white;


    // ============================================================
    // DEFAULT SETTINGS
    // Dipakai saat component baru ditambahkan atau saat Reset Component.
    // Tidak menghapus object yang sudah dipilih.
    // ============================================================

    private void Reset()
    {
        enableTTDWave = true;
        ttdRevealDuration = 3f;
        ttdRevealDelay = 0f;

        enablePolkadot = true;
        polkadotFadeDuration = 0.5f;

        enableTulisanStatis = true;
        tulisanStatisFadeDuration = 0.5f;

        enableGeserPosisi = true;
        geserStartPosition = new Vector2(1307.5f, -214f);
        geserTargetPosition = new Vector2(107.5f, -214f);
        geserDuration = 2f;

        enableGlitter = true;
        loopGlitter = true;
        glitterSpeed = 1.4f;
        glitterWidth = 0.10f;
        glitterStrength = 1.5f;
        glitterSoftWidth = 0.25f;
        sparkleStrength = 1f;
        glitterColor = Color.white;
    }


    // ============================================================
    // SHADER PROPERTY IDS
    // ============================================================

    private static readonly int RevealID =
        Shader.PropertyToID("_Reveal");

    private static readonly int ShinePositionID =
        Shader.PropertyToID("_ShinePosition");

    private static readonly int ShineWidthID =
        Shader.PropertyToID("_ShineWidth");

    private static readonly int ShineStrengthID =
        Shader.PropertyToID("_ShineStrength");

    private static readonly int SoftWidthID =
        Shader.PropertyToID("_SoftWidth");

    private static readonly int ShineColorID =
        Shader.PropertyToID("_ShineColor");

    private static readonly int SparkleStrengthID =
        Shader.PropertyToID("_SparkleStrength");


    // ============================================================
    // TTD INTERNAL
    // ============================================================

    private Image ttdImage;
    private CanvasGroup ttdCanvasGroup;
    private Material ttdMaterial;

    private Coroutine ttdAnimation;
    private Coroutine ttdGlitter;


    // ============================================================
    // POLKADOT INTERNAL
    // ============================================================

    private Image polkadotImage;
    private CanvasGroup polkadotCanvasGroup;
    private Material polkadotMaterial;

    private Coroutine polkadotAnimation;
    private Coroutine polkadotGlitter;


    // ============================================================
    // TULISAN STATIS INTERNAL
    // ============================================================

    private CanvasGroup tulisanStatisGroup1;
    private CanvasGroup tulisanStatisGroup2;
    private CanvasGroup tulisanStatisGroup3;
    private CanvasGroup tulisanStatisGroup4;

    private Coroutine tulisanStatisAnimation;


    // ============================================================
    // GESER POSISI INTERNAL
    // ============================================================

    private RectTransform geserPosisiRectTransform;
    private CanvasGroup geserPosisiCanvasGroup;

    private Coroutine geserPosisiAnimation;


    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        SetupTTDWave();
        SetupPolkadot();
        SetupTulisanStatis();
        SetupGeserPosisi();
    }


    private void OnEnable()
    {
        SetupTTDWave();
        SetupPolkadot();
        SetupTulisanStatis();
        SetupGeserPosisi();

        // SEMUA OBJECT HIDDEN TERLEBIH DAHULU.
        // Tidak ada object hiasan yang muncul sebelum
        // SECOND OBJECT dari Animation Teks Jawaban.
        HideAllDecorationsImmediately();

        // Jangan langsung menjalankan animasi.
        // Tunggu titik mulai SECOND OBJECT dari Animation Teks Jawaban.
        if (syncWithSecondObject)
        {
            SetupSyncWithTeksJawaban();
        }
        else
        {
            Play();
        }
    }

    // ============================================================
    // SYNC DENGAN SECOND OBJECT ANIMATION TEKS JAWABAN
    // ============================================================

    private void SetupSyncWithTeksJawaban()
    {
        waitingForSecondObject = true;
        animationTriggeredThisCycle = false;

        // Bersihkan listener lama agar tidak terdaftar dua kali.
        UnsubscribeFromTeksJawaban();

        // --------------------------------------------------------
        // TEXT RIGHT
        // --------------------------------------------------------
        if (textRightAnimator != null)
        {
            textRightAnimator.OnSecondObjectStarted -=
                HandleSecondObjectStarted;

            textRightAnimator.OnSecondObjectStarted +=
                HandleSecondObjectStarted;

            textRightAnimatorInfo =
                textRightAnimator.gameObject.name;
        }
        else
        {
            textRightAnimatorInfo =
                "NO OBJECT SELECTED";
        }

        // --------------------------------------------------------
        // TEXT WRONG
        // --------------------------------------------------------
        if (textWrongAnimator != null)
        {
            textWrongAnimator.OnSecondObjectStarted -=
                HandleSecondObjectStarted;

            textWrongAnimator.OnSecondObjectStarted +=
                HandleSecondObjectStarted;

            textWrongAnimatorInfo =
                textWrongAnimator.gameObject.name;
        }
        else
        {
            textWrongAnimatorInfo =
                "NO OBJECT SELECTED";
        }

        if (textRightAnimator == null &&
            textWrongAnimator == null)
        {
            Debug.LogWarning(
                "UniversalAnswerAnimation pada '" +
                gameObject.name +
                "': belum ada Animation Teks Jawaban " +
                "untuk Text Right maupun Text Wrong."
            );

            return;
        }

        // Jika salah satu animator sudah sampai SECOND sebelum listener
        // terpasang, langsung jalankan hiasan.
        if (textRightAnimator != null &&
            textRightAnimator.IsSecondObjectStarted)
        {
            HandleSecondObjectStarted();
            return;
        }

        if (textWrongAnimator != null &&
            textWrongAnimator.IsSecondObjectStarted)
        {
            HandleSecondObjectStarted();
            return;
        }
    }

    private void HandleSecondObjectStarted()
    {
        if (!isActiveAndEnabled)
            return;

        if (!syncWithSecondObject)
            return;

        // Text Right dan Text Wrong sama-sama bisa mengirim event.
        // Hiasan hanya boleh dimainkan sekali untuk satu siklus.
        if (animationTriggeredThisCycle)
            return;

        if (!waitingForSecondObject)
            return;

        waitingForSecondObject = false;
        animationTriggeredThisCycle = true;

        // SEMUA animasi mulai tepat ketika SECOND OBJECT dari
        // Text Right atau Text Wrong mulai.
        Play();
    }

    private void UnsubscribeFromTeksJawaban()
    {
        if (textRightAnimator != null)
        {
            textRightAnimator.OnSecondObjectStarted -=
                HandleSecondObjectStarted;
        }

        if (textWrongAnimator != null)
        {
            textWrongAnimator.OnSecondObjectStarted -=
                HandleSecondObjectStarted;
        }
    }
    private void OnDisable()
    {
        UnsubscribeFromTeksJawaban();
        waitingForSecondObject = false;
        animationTriggeredThisCycle = false;
        StopAllAnimations();
    }


    private void OnDestroy()
    {
        UnsubscribeFromTeksJawaban();
        StopAllAnimations();

        DestroyMaterial(ref ttdMaterial);
        DestroyMaterial(ref polkadotMaterial);
    }


    // ============================================================
    // SETUP TTD WAVE
    // ============================================================

    private void SetupTTDWave()
    {
        if (ttdWaveObject == null)
        {
            ttdWaveObjectInfo =
                "NO OBJECT SELECTED";

            return;
        }


        ttdWaveObjectInfo =
            ttdWaveObject.name;


        ttdImage =
            ttdWaveObject.GetComponent<Image>();


        if (ttdImage == null)
        {
            ttdImage =
                ttdWaveObject
                .GetComponentInChildren<Image>();
        }


        if (ttdImage == null)
        {
            Debug.LogWarning(
                "TTD WAVE: Object '" +
                ttdWaveObject.name +
                "' tidak memiliki Image."
            );

            return;
        }


        ttdCanvasGroup =
            ttdWaveObject
            .GetComponent<CanvasGroup>();


        if (ttdCanvasGroup == null)
        {
            ttdCanvasGroup =
                ttdWaveObject
                .AddComponent<CanvasGroup>();
        }


        CreateTTDMaterial();
    }


    // ============================================================
    // SETUP POLKADOT
    // ============================================================

    private void SetupPolkadot()
    {
        if (polkadotObject == null)
        {
            polkadotObjectInfo =
                "NO OBJECT SELECTED";

            return;
        }


        polkadotObjectInfo =
            polkadotObject.name;


        polkadotImage =
            polkadotObject.GetComponent<Image>();


        if (polkadotImage == null)
        {
            polkadotImage =
                polkadotObject
                .GetComponentInChildren<Image>();
        }


        if (polkadotImage == null)
        {
            Debug.LogWarning(
                "POLKADOT: Object '" +
                polkadotObject.name +
                "' tidak memiliki Image."
            );

            return;
        }


        polkadotCanvasGroup =
            polkadotObject
            .GetComponent<CanvasGroup>();


        if (polkadotCanvasGroup == null)
        {
            polkadotCanvasGroup =
                polkadotObject
                .AddComponent<CanvasGroup>();
        }


        CreatePolkadotMaterial();
    }


    // ============================================================
    // SETUP TULISAN STATIS
    // ============================================================

    private void SetupTulisanStatis()
    {
        // OBJECT 1

        if (tulisanStatisObject1 != null)
        {
            tulisanStatisObject1Info =
                tulisanStatisObject1.name;


            tulisanStatisGroup1 =
                tulisanStatisObject1
                .GetComponent<CanvasGroup>();


            if (tulisanStatisGroup1 == null)
            {
                tulisanStatisGroup1 =
                    tulisanStatisObject1
                    .AddComponent<CanvasGroup>();
            }
        }
        else
        {
            tulisanStatisObject1Info =
                "NO OBJECT SELECTED";
        }


        // OBJECT 2

        if (tulisanStatisObject2 != null)
        {
            tulisanStatisObject2Info =
                tulisanStatisObject2.name;


            tulisanStatisGroup2 =
                tulisanStatisObject2
                .GetComponent<CanvasGroup>();


            if (tulisanStatisGroup2 == null)
            {
                tulisanStatisGroup2 =
                    tulisanStatisObject2
                    .AddComponent<CanvasGroup>();
            }
        }
        else
        {
            tulisanStatisObject2Info =
                "NO OBJECT SELECTED";
        }


        // OBJECT 3

        if (tulisanStatisObject3 != null)
        {
            tulisanStatisObject3Info =
                tulisanStatisObject3.name;


            tulisanStatisGroup3 =
                tulisanStatisObject3
                .GetComponent<CanvasGroup>();


            if (tulisanStatisGroup3 == null)
            {
                tulisanStatisGroup3 =
                    tulisanStatisObject3
                    .AddComponent<CanvasGroup>();
            }
        }
        else
        {
            tulisanStatisObject3Info =
                "NO OBJECT SELECTED";
        }


        // OBJECT 4

        if (tulisanStatisObject4 != null)
        {
            tulisanStatisObject4Info =
                tulisanStatisObject4.name;


            tulisanStatisGroup4 =
                tulisanStatisObject4
                .GetComponent<CanvasGroup>();


            if (tulisanStatisGroup4 == null)
            {
                tulisanStatisGroup4 =
                    tulisanStatisObject4
                    .AddComponent<CanvasGroup>();
            }
        }
        else
        {
            tulisanStatisObject4Info =
                "NO OBJECT SELECTED";
        }
    }


    // ============================================================
    // SETUP GESER POSISI
    // ============================================================

    private void SetupGeserPosisi()
    {
        if (geserPosisiObject == null)
        {
            geserPosisiObjectInfo =
                "NO OBJECT SELECTED";

            geserPosisiRectTransform = null;

            return;
        }


        geserPosisiObjectInfo =
            geserPosisiObject.name;


        geserPosisiRectTransform =
            geserPosisiObject
            .GetComponent<RectTransform>();


        if (geserPosisiRectTransform == null)
        {
            Debug.LogWarning(
                "GESER POSISI: Object '" +
                geserPosisiObject.name +
                "' tidak memiliki RectTransform."
            );
        }

        // CanvasGroup hanya dipakai untuk menyembunyikan object
        // sebelum animasi dimulai. Tidak ada animasi alpha.
        geserPosisiCanvasGroup =
            geserPosisiObject.GetComponent<CanvasGroup>();

        if (geserPosisiCanvasGroup == null)
        {
            geserPosisiCanvasGroup =
                geserPosisiObject.AddComponent<CanvasGroup>();
        }
    }


    // ============================================================
    // CREATE TTD MATERIAL
    // ============================================================

    private void CreateTTDMaterial()
    {
        if (ttdImage == null)
            return;


        if (ttdMaterial != null)
            return;


        Material source =
            ttdImage.material;


        if (source == null)
        {
            source =
                ttdImage.defaultMaterial;
        }


        if (source == null)
            return;


        ttdMaterial =
            new Material(source);


        ttdMaterial.name =
            source.name +
            " (Runtime TTD - " +
            ttdWaveObject.name +
            ")";


        ttdImage.material =
            ttdMaterial;


        ApplyGlitterSettings(
            ttdMaterial
        );
    }


    // ============================================================
    // CREATE POLKADOT MATERIAL
    // ============================================================

    private void CreatePolkadotMaterial()
    {
        if (polkadotImage == null)
            return;


        if (polkadotMaterial != null)
            return;


        Material source =
            polkadotImage.material;


        if (source == null)
        {
            source =
                polkadotImage.defaultMaterial;
        }


        if (source == null)
            return;


        polkadotMaterial =
            new Material(source);


        polkadotMaterial.name =
            source.name +
            " (Runtime Polkadot - " +
            polkadotObject.name +
            ")";


        polkadotImage.material =
            polkadotMaterial;


        ApplyGlitterSettings(
            polkadotMaterial
        );
    }


    // ============================================================
    // GLITTER SETTINGS
    // ============================================================

    private void ApplyGlitterSettings(
        Material material
    )
    {
        if (material == null)
            return;


        if (material.HasProperty(
            ShineWidthID))
        {
            material.SetFloat(
                ShineWidthID,
                glitterWidth
            );
        }


        if (material.HasProperty(
            ShineStrengthID))
        {
            material.SetFloat(
                ShineStrengthID,
                glitterStrength
            );
        }


        if (material.HasProperty(
            SoftWidthID))
        {
            material.SetFloat(
                SoftWidthID,
                glitterSoftWidth
            );
        }


        if (material.HasProperty(
            ShineColorID))
        {
            material.SetColor(
                ShineColorID,
                glitterColor
            );
        }


        if (material.HasProperty(
            SparkleStrengthID))
        {
            material.SetFloat(
                SparkleStrengthID,
                sparkleStrength
            );
        }
    }


    // ============================================================
    // PLAY EVERYTHING
    // ============================================================

    public void Play()
    {
        StopAllAnimations();


        if (enableTTDWave)
        {
            PlayTTDWave();
        }


        if (enablePolkadot)
        {
            PlayPolkadot();
        }


        if (enableTulisanStatis)
        {
            PlayTulisanStatis();
        }


        if (enableGeserPosisi)
        {
            PlayGeserPosisi();
        }
    }


    // ============================================================
    // TTD WAVE
    // ============================================================

    public void PlayTTDWave()
    {
        if (!enableTTDWave)
            return;


        if (ttdImage == null)
            return;


        if (ttdMaterial == null)
        {
            CreateTTDMaterial();
        }


        StopTTD();


        ttdAnimation =
            StartCoroutine(
                TTDWaveSequence()
            );
    }


    private IEnumerator TTDWaveSequence()
    {
        SetReveal(
            ttdMaterial,
            0f
        );


        SetAlpha(
            ttdCanvasGroup,
            1f
        );


        SetShinePosition(
            ttdMaterial,
            -0.2f
        );


        if (ttdRevealDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(
                ttdRevealDelay
            );
        }


        float timer = 0f;


        while (
            timer <
            ttdRevealDuration
        )
        {
            timer +=
                Time.unscaledDeltaTime;


            float progress;


            if (ttdRevealDuration <= 0f)
            {
                progress = 1f;
            }
            else
            {
                progress =
                    timer /
                    ttdRevealDuration;
            }


            progress =
                Mathf.Clamp01(
                    progress
                );


            SetReveal(
                ttdMaterial,
                progress
            );


            yield return null;
        }


        SetReveal(
            ttdMaterial,
            1f
        );


        if (enableGlitter)
        {
            StartTTDGlitter();
        }


        ttdAnimation = null;
    }


    // ============================================================
    // POLKADOT
    // ============================================================

    public void PlayPolkadot()
    {
        if (!enablePolkadot)
            return;


        if (polkadotImage == null)
            return;


        if (polkadotMaterial == null)
        {
            CreatePolkadotMaterial();
        }


        StopPolkadot();


        polkadotAnimation =
            StartCoroutine(
                PolkadotSequence()
            );
    }


    private IEnumerator PolkadotSequence()
    {
        SetReveal(
            polkadotMaterial,
            1f
        );


        SetShinePosition(
            polkadotMaterial,
            -0.2f
        );


        SetAlpha(
            polkadotCanvasGroup,
            0f
        );


        float timer = 0f;


        while (
            timer <
            polkadotFadeDuration
        )
        {
            timer +=
                Time.unscaledDeltaTime;


            float progress;


            if (
                polkadotFadeDuration <= 0f
            )
            {
                progress = 1f;
            }
            else
            {
                progress =
                    timer /
                    polkadotFadeDuration;
            }


            progress =
                Mathf.Clamp01(
                    progress
                );


            SetAlpha(
                polkadotCanvasGroup,
                progress
            );


            yield return null;
        }


        SetAlpha(
            polkadotCanvasGroup,
            1f
        );


        if (enableGlitter)
        {
            StartPolkadotGlitter();
        }


        polkadotAnimation = null;
    }


    // ============================================================
    // TULISAN STATIS
    // 4 OBJECT
    // ============================================================

    public void PlayTulisanStatis()
    {
        if (!enableTulisanStatis)
            return;


        StopTulisanStatis();


        tulisanStatisAnimation =
            StartCoroutine(
                TulisanStatisSequence()
            );
    }


    private IEnumerator TulisanStatisSequence()
    {
        SetAlpha(
            tulisanStatisGroup1,
            0f
        );


        SetAlpha(
            tulisanStatisGroup2,
            0f
        );


        SetAlpha(
            tulisanStatisGroup3,
            0f
        );


        SetAlpha(
            tulisanStatisGroup4,
            0f
        );


        float timer = 0f;


        while (
            timer <
            tulisanStatisFadeDuration
        )
        {
            timer +=
                Time.unscaledDeltaTime;


            float progress;


            if (
                tulisanStatisFadeDuration <= 0f
            )
            {
                progress = 1f;
            }
            else
            {
                progress =
                    timer /
                    tulisanStatisFadeDuration;
            }


            progress =
                Mathf.Clamp01(
                    progress
                );


            SetAlpha(
                tulisanStatisGroup1,
                progress
            );


            SetAlpha(
                tulisanStatisGroup2,
                progress
            );


            SetAlpha(
                tulisanStatisGroup3,
                progress
            );


            SetAlpha(
                tulisanStatisGroup4,
                progress
            );


            yield return null;
        }


        SetAlpha(
            tulisanStatisGroup1,
            1f
        );


        SetAlpha(
            tulisanStatisGroup2,
            1f
        );


        SetAlpha(
            tulisanStatisGroup3,
            1f
        );


        SetAlpha(
            tulisanStatisGroup4,
            1f
        );


        tulisanStatisAnimation = null;
    }


    // ============================================================
    // GESER POSISI
    //
    // START:
    // X 1307.5
    // Y -214
    //
    // TARGET:
    // X 107.5
    // Y -214
    //
    // DURASI:
    // 2 DETIK
    //
    // TANPA:
    // - ALPHA
    // - REVEAL
    // - GLITTER
    // - MATERIAL
    // ============================================================

    public void PlayGeserPosisi()
    {
        if (!enableGeserPosisi)
            return;


        if (geserPosisiRectTransform == null)
        {
            SetupGeserPosisi();
        }


        if (geserPosisiRectTransform == null)
            return;


        StopGeserPosisi();


        geserPosisiAnimation =
            StartCoroutine(
                GeserPosisiSequence()
            );
    }


    private IEnumerator GeserPosisiSequence()
    {
        // ========================================================
        // TAMPILKAN OBJECT SECARA INSTAN
        // Tidak ada animasi/fade alpha.
        // ========================================================

        SetAlpha(geserPosisiCanvasGroup, 1f);

        // ========================================================
        // POSISI AWAL
        // ========================================================

        geserPosisiRectTransform.anchoredPosition =
            geserStartPosition;


        // ========================================================
        // DURASI 2 DETIK
        // ========================================================

        float timer = 0f;


        while (
            timer <
            geserDuration
        )
        {
            timer +=
                Time.unscaledDeltaTime;


            float progress;


            if (geserDuration <= 0f)
            {
                progress = 1f;
            }
            else
            {
                progress =
                    timer /
                    geserDuration;
            }


            progress =
                Mathf.Clamp01(
                    progress
                );


            // LINEAR
            geserPosisiRectTransform.anchoredPosition =
                Vector2.Lerp(
                    geserStartPosition,
                    geserTargetPosition,
                    progress
                );


            yield return null;
        }


        // ========================================================
        // PASTIKAN TEPAT DI TARGET
        // ========================================================

        geserPosisiRectTransform.anchoredPosition =
            geserTargetPosition;


        geserPosisiAnimation = null;
    }


    // ============================================================
    // TTD GLITTER
    // ============================================================

    private void StartTTDGlitter()
    {
        if (!enableGlitter)
            return;


        StopTTDGlitter();


        ttdGlitter =
            StartCoroutine(
                GlitterLoop(
                    ttdMaterial
                )
            );
    }


    // ============================================================
    // POLKADOT GLITTER
    // ============================================================

    private void StartPolkadotGlitter()
    {
        if (!enableGlitter)
            return;


        StopPolkadotGlitter();


        polkadotGlitter =
            StartCoroutine(
                GlitterLoop(
                    polkadotMaterial
                )
            );
    }


    // ============================================================
    // GLITTER LOOP
    // KIRI -> KANAN -> RESET
    // ============================================================

    private IEnumerator GlitterLoop(
        Material material
    )
    {
        if (material == null)
            yield break;


        while (true)
        {
            float position =
                -0.2f;


            SetShinePosition(
                material,
                position
            );


            while (
                position <
                1.2f
            )
            {
                position +=
                    glitterSpeed *
                    Time.unscaledDeltaTime;


                position =
                    Mathf.Min(
                        position,
                        1.2f
                    );


                SetShinePosition(
                    material,
                    position
                );


                yield return null;
            }


            if (!loopGlitter)
            {
                SetShinePosition(
                    material,
                    1.2f
                );


                yield break;
            }


            SetShinePosition(
                material,
                -0.2f
            );


            yield return null;
        }
    }


    // ============================================================
    // SET REVEAL
    // ============================================================

    private void SetReveal(
        Material material,
        float value
    )
    {
        if (material == null)
            return;


        if (!material.HasProperty(
            RevealID))
            return;


        material.SetFloat(
            RevealID,
            Mathf.Clamp01(
                value
            )
        );
    }


    // ============================================================
    // SET ALPHA
    // ============================================================

    private void SetAlpha(
        CanvasGroup group,
        float value
    )
    {
        if (group == null)
            return;


        group.alpha =
            Mathf.Clamp01(
                value
            );
    }


    // ============================================================
    // SET SHINE
    // ============================================================

    private void SetShinePosition(
        Material material,
        float value
    )
    {
        if (material == null)
            return;


        if (!material.HasProperty(
            ShinePositionID))
            return;


        material.SetFloat(
            ShinePositionID,
            value
        );
    }


    // ============================================================
    // HIDE SEMUA OBJECT HIASAN TERLEBIH DAHULU
    // ============================================================

    private void HideAllDecorationsImmediately()
    {
        // TTD WAVE: hidden melalui Reveal.
        SetReveal(ttdMaterial, 0f);
        SetAlpha(ttdCanvasGroup, 1f);
        SetShinePosition(ttdMaterial, -0.2f);

        // POLKADOT: hidden melalui alpha.
        SetReveal(polkadotMaterial, 1f);
        SetAlpha(polkadotCanvasGroup, 0f);
        SetShinePosition(polkadotMaterial, -0.2f);

        // TULISAN STATIS: hidden melalui alpha.
        SetAlpha(tulisanStatisGroup1, 0f);
        SetAlpha(tulisanStatisGroup2, 0f);
        SetAlpha(tulisanStatisGroup3, 0f);
        SetAlpha(tulisanStatisGroup4, 0f);

        // GESER POSISI: hidden melalui CanvasGroup.
        // Bukan fade; nanti langsung alpha 1 saat Play().
        SetAlpha(geserPosisiCanvasGroup, 0f);

        // Pastikan posisi awal sudah benar.
        if (geserPosisiRectTransform != null)
        {
            geserPosisiRectTransform.anchoredPosition =
                geserStartPosition;
        }
    }

    // ============================================================
    // SIAPKAN OBJECT SAAT ANIMASI MULAI
    // ============================================================

    private void PrepareObjectsForPlay()
    {
        // TTD harus langsung terlihat, lalu Reveal berjalan.
        SetAlpha(ttdCanvasGroup, 1f);
        SetReveal(ttdMaterial, 0f);

        // Polkadot dan tulisan statis mulai dari alpha 0
        // karena keduanya memang punya fade-in.
        SetAlpha(polkadotCanvasGroup, 0f);

        SetAlpha(tulisanStatisGroup1, 0f);
        SetAlpha(tulisanStatisGroup2, 0f);
        SetAlpha(tulisanStatisGroup3, 0f);
        SetAlpha(tulisanStatisGroup4, 0f);

        // Geser tidak memakai fade.
        // Alpha 1 diberikan instan ketika sequence dimulai.
        SetAlpha(geserPosisiCanvasGroup, 1f);
    }


    // ============================================================
    // SHOW TTD
    // ============================================================

    public void ShowTTDImmediately()
    {
        StopTTD();


        SetReveal(
            ttdMaterial,
            1f
        );


        SetAlpha(
            ttdCanvasGroup,
            1f
        );


        SetShinePosition(
            ttdMaterial,
            -0.2f
        );


        if (enableGlitter)
        {
            StartTTDGlitter();
        }
    }


    // ============================================================
    // SHOW POLKADOT
    // ============================================================

    public void ShowPolkadotImmediately()
    {
        StopPolkadot();


        SetReveal(
            polkadotMaterial,
            1f
        );


        SetAlpha(
            polkadotCanvasGroup,
            1f
        );


        SetShinePosition(
            polkadotMaterial,
            -0.2f
        );


        if (enableGlitter)
        {
            StartPolkadotGlitter();
        }
    }


    // ============================================================
    // SHOW TULISAN STATIS
    // ============================================================

    public void ShowTulisanStatisImmediately()
    {
        StopTulisanStatis();


        SetAlpha(
            tulisanStatisGroup1,
            1f
        );


        SetAlpha(
            tulisanStatisGroup2,
            1f
        );


        SetAlpha(
            tulisanStatisGroup3,
            1f
        );


        SetAlpha(
            tulisanStatisGroup4,
            1f
        );
    }


    // ============================================================
    // SHOW GESER POSISI
    // ============================================================

    public void ShowGeserPosisiImmediately()
    {
        StopGeserPosisi();


        if (geserPosisiRectTransform == null)
        {
            SetupGeserPosisi();
        }


        if (geserPosisiRectTransform == null)
            return;


        geserPosisiRectTransform.anchoredPosition =
            geserTargetPosition;
    }


    // ============================================================
    // HIDE TTD
    // ============================================================

    public void HideTTDImmediately()
    {
        StopTTD();


        SetReveal(
            ttdMaterial,
            0f
        );


        SetAlpha(
            ttdCanvasGroup,
            1f
        );


        SetShinePosition(
            ttdMaterial,
            -0.2f
        );
    }


    // ============================================================
    // HIDE POLKADOT
    // ============================================================

    public void HidePolkadotImmediately()
    {
        StopPolkadot();


        SetReveal(
            polkadotMaterial,
            1f
        );


        SetAlpha(
            polkadotCanvasGroup,
            0f
        );


        SetShinePosition(
            polkadotMaterial,
            -0.2f
        );
    }


    // ============================================================
    // HIDE TULISAN STATIS
    // ============================================================

    public void HideTulisanStatisImmediately()
    {
        StopTulisanStatis();


        SetAlpha(
            tulisanStatisGroup1,
            0f
        );


        SetAlpha(
            tulisanStatisGroup2,
            0f
        );


        SetAlpha(
            tulisanStatisGroup3,
            0f
        );


        SetAlpha(
            tulisanStatisGroup4,
            0f
        );
    }


    // ============================================================
    // RESET GESER POSISI
    // ============================================================

    public void ResetGeserPosisiImmediately()
    {
        StopGeserPosisi();


        if (geserPosisiRectTransform == null)
        {
            SetupGeserPosisi();
        }


        if (geserPosisiRectTransform == null)
            return;


        geserPosisiRectTransform.anchoredPosition =
            geserStartPosition;
    }


    // ============================================================
    // STOP TTD
    // ============================================================

    private void StopTTD()
    {
        if (ttdAnimation != null)
        {
            StopCoroutine(
                ttdAnimation
            );


            ttdAnimation = null;
        }


        StopTTDGlitter();
    }


    // ============================================================
    // STOP POLKADOT
    // ============================================================

    private void StopPolkadot()
    {
        if (polkadotAnimation != null)
        {
            StopCoroutine(
                polkadotAnimation
            );


            polkadotAnimation = null;
        }


        StopPolkadotGlitter();
    }


    // ============================================================
    // STOP TULISAN STATIS
    // ============================================================

    private void StopTulisanStatis()
    {
        if (tulisanStatisAnimation != null)
        {
            StopCoroutine(
                tulisanStatisAnimation
            );


            tulisanStatisAnimation = null;
        }
    }


    // ============================================================
    // STOP GESER POSISI
    // ============================================================

    private void StopGeserPosisi()
    {
        if (geserPosisiAnimation != null)
        {
            StopCoroutine(
                geserPosisiAnimation
            );


            geserPosisiAnimation = null;
        }
    }


    // ============================================================
    // STOP TTD GLITTER
    // ============================================================

    private void StopTTDGlitter()
    {
        if (ttdGlitter != null)
        {
            StopCoroutine(
                ttdGlitter
            );


            ttdGlitter = null;
        }
    }


    // ============================================================
    // STOP POLKADOT GLITTER
    // ============================================================

    private void StopPolkadotGlitter()
    {
        if (polkadotGlitter != null)
        {
            StopCoroutine(
                polkadotGlitter
            );


            polkadotGlitter = null;
        }
    }


    // ============================================================
    // STOP ALL
    // ============================================================

    private void StopAllAnimations()
    {
        StopTTD();
        StopPolkadot();
        StopTulisanStatis();
        StopGeserPosisi();
    }


    // ============================================================
    // DESTROY MATERIAL
    // ============================================================

    private void DestroyMaterial(
        ref Material material
    )
    {
        if (material == null)
            return;


        Destroy(material);


        material = null;
    }


#if UNITY_EDITOR

    // ============================================================
    // INSPECTOR INFO
    // ============================================================

    private void OnValidate()
    {
        textRightAnimatorInfo =
            textRightAnimator != null
                ? textRightAnimator.gameObject.name
                : "NO OBJECT SELECTED";

        textWrongAnimatorInfo =
            textWrongAnimator != null
                ? textWrongAnimator.gameObject.name
                : "NO OBJECT SELECTED";

        // TTD

        if (ttdWaveObject != null)
        {
            ttdWaveObjectInfo =
                ttdWaveObject.name;
        }
        else
        {
            ttdWaveObjectInfo =
                "NO OBJECT SELECTED";
        }


        // POLKADOT

        if (polkadotObject != null)
        {
            polkadotObjectInfo =
                polkadotObject.name;
        }
        else
        {
            polkadotObjectInfo =
                "NO OBJECT SELECTED";
        }


        // TULISAN STATIS 1

        if (tulisanStatisObject1 != null)
        {
            tulisanStatisObject1Info =
                tulisanStatisObject1.name;
        }
        else
        {
            tulisanStatisObject1Info =
                "NO OBJECT SELECTED";
        }


        // TULISAN STATIS 2

        if (tulisanStatisObject2 != null)
        {
            tulisanStatisObject2Info =
                tulisanStatisObject2.name;
        }
        else
        {
            tulisanStatisObject2Info =
                "NO OBJECT SELECTED";
        }


        // TULISAN STATIS 3

        if (tulisanStatisObject3 != null)
        {
            tulisanStatisObject3Info =
                tulisanStatisObject3.name;
        }
        else
        {
            tulisanStatisObject3Info =
                "NO OBJECT SELECTED";
        }


        // TULISAN STATIS 4

        if (tulisanStatisObject4 != null)
        {
            tulisanStatisObject4Info =
                tulisanStatisObject4.name;
        }
        else
        {
            tulisanStatisObject4Info =
                "NO OBJECT SELECTED";
        }


        // GESER POSISI

        if (geserPosisiObject != null)
        {
            geserPosisiObjectInfo =
                geserPosisiObject.name;
        }
        else
        {
            geserPosisiObjectInfo =
                "NO OBJECT SELECTED";
        }
    }

#endif
}