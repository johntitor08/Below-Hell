using TMPro;
using UnityEngine;

#if !UNITY_WEBGL

using Firebase.Database;

#endif

public class SPSPlayerComponents : MonoBehaviour
{
#if !UNITY_WEBGL

    private DatabaseReference databaseReference;

#endif

    private UserManager userManager;
    [SerializeField] private SPSShootingSystem shootingSystem;
    private SPSGameManager gameManager;
    private SetHighscore setHighscore;
    private SpriteRenderer spriteRenderer;
    private SpriteRenderer spriteRendererIcon;
    [SerializeField] private TMP_Text usernameText;
    [SerializeField] private int maxHealth = 30;
    private int currentHealth;
    public int enemyKill = 0;
    private readonly ShooterPowerupTimers powerups = new();
    private readonly InvisibilityFade fade = new();

    public bool isInvisible => powerups.IsInvisible;

    private void Start()
    {
#if !UNITY_WEBGL

        databaseReference = FirebaseDatabase.DefaultInstance.RootReference;

#endif

        userManager = UserManager.Instance;
        usernameText.text = userManager.user.username;
        gameManager = GameObject.Find("Manager").GetComponent<SPSGameManager>();
        setHighscore = GameObject.Find("Manager").GetComponent<SetHighscore>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRendererIcon = transform.Find("MinimapIcon").GetComponent<SpriteRenderer>();
        currentHealth = maxHealth;
        usernameText.color = new Color32(255, 221, 0, 255);
    }

    private void Update()
    {
        float alpha = powerups.IsInvisible
            ? fade.FadeOutAlpha(Time.deltaTime)
            : fade.FadeInAlpha(Time.deltaTime);
        InvisibilityFade.ApplyAlpha(spriteRenderer, alpha);
        InvisibilityFade.ApplyAlpha(spriteRendererIcon, alpha);

        shootingSystem.fireFrequency = powerups.CurrentFireInterval;
        shootingSystem.isBiggerBullet = powerups.IsBiggerBullet;

        powerups.Tick(Time.deltaTime);
        gameManager.scoreText.text = "Score: " + enemyKill;
        SetHighscore();
    }

    public void TakeDamage(int damageAmount)
    {
        currentHealth -= damageAmount;

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        spriteRenderer.color -= new Color32(0, 5, 5, 0);
        spriteRendererIcon.color -= new Color32(0, 5, 5, 0);
    }

    private void Die()
    {
        gameManager.isJustDied = true;
        gameManager.scoreTextInPanelPlayerDied.text = "Your score is: " + enemyKill;
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (powerups.TryConsume(collision, out bool invisibilityJustStarted))
        {
            if (invisibilityJustStarted)
            {
                fade.BeginFadeOut();
            }

            return;
        }

        if (collision.gameObject.CompareTag("Health"))
        {
            currentHealth = Mathf.Min(currentHealth + 1, maxHealth);
            spriteRenderer.color += new Color32(0, 5, 5, 0);
            spriteRendererIcon.color += new Color32(0, 5, 5, 0);
            Destroy(collision.gameObject);
        }
    }

    private void SetHighscore()
    {
        if (enemyKill > userManager.user.highscore)
        {
            userManager.user.highscore = enemyKill;

#if UNITY_WEBGL

            StartCoroutine(setHighscore.SaveHighscoreToDatabase(userManager.user, userManager.IdToken));

#else

            StartCoroutine(setHighscore.SaveHighscoreToDatabase(databaseReference, userManager.user));

#endif
        }
    }
}
