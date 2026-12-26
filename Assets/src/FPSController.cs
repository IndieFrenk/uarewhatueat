using UnityEngine;

/// <summary>
/// Sistema di controllo First Person completo per Unity 6000 HDRP
/// Gestisce movimento, visuale, corsa, salto e interazione con la fisica
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FPSController : MonoBehaviour
{
    // Passo unico dentro e fuori: 1,5 m/s, corsa 2,4 m/s, nessuna oscillazione, mouse smorzato. E' la camminata
    // che si aveva all'aperto quando il controllo "a terra" falliva sul Terrain (5 e 8 m/s per airControl 0,3).
    [Header("Movimento")]
    [Tooltip("Velocità di camminata normale")]
    /// <summary>Fino a quando (Time.time) si scappa: passo più veloce, comandi invariati.</summary>
    public static float Paura;
    [SerializeField] private float walkSpeed = 1.5f;
    
    [Tooltip("Velocità durante la corsa")]
    [SerializeField] private float runSpeed = 2.4f;
    
    [Tooltip("Velocità durante il crouch")]
    [SerializeField] private float crouchSpeed = .75f;
    
    [Tooltip("Tempo per raggiungere la velocità massima")]
    [SerializeField] private float accelerationTime = 0.1f;
    
    [Tooltip("Tempo per fermarsi completamente")]
    [SerializeField] private float decelerationTime = 0.1f;

    [Header("Salto e Gravità")]
    [Tooltip("Altezza del salto")]
    [SerializeField] private float jumpHeight = 2f;
    
    [Tooltip("Forza di gravità personalizzata")]
    [SerializeField] private float gravity = -20f;
    
    [Tooltip("Numero di salti consecutivi possibili (1 = singolo, 2 = doppio, ecc.)")]
    [SerializeField] private int maxJumps = 1;

    [Header("Controllo Visuale")]
    [Tooltip("Transform della camera (assegnare manualmente)")]
    [SerializeField] private Transform cameraTransform;
    
    [Tooltip("Sensibilità mouse orizzontale")]
    [SerializeField] private float mouseSensitivityX = 2f;
    
    [Tooltip("Sensibilità mouse verticale")]
    [SerializeField] private float mouseSensitivityY = 2f;
    
    [Tooltip("Smorzamento della visuale (più alto = più diretto)")]
    [SerializeField] private float lookSmoothing = 10f;

    [Tooltip("Limite angolo di rotazione verso l'alto")]
    [SerializeField] private float maxLookUpAngle = 80f;
    
    [Tooltip("Limite angolo di rotazione verso il basso")]
    [SerializeField] private float maxLookDownAngle = 80f;
    
    [Header("Crouch")]
    [Tooltip("Abilita il sistema di crouch")]
    [SerializeField] private bool enableCrouch = true;
    
    [Tooltip("Altezza del controller in piedi")]
    [SerializeField] private float standingHeight = 2f;
    
    [Tooltip("Altezza del controller accovacciato")]
    [SerializeField] private float crouchHeight = 1f;
    
    [Tooltip("Velocità transizione crouch")]
    [SerializeField] private float crouchSpeed_transition = 10f;

    [Header("Opzioni Avanzate")]
    [Tooltip("Movimento aereo permesso (% della velocità normale)")]
    [SerializeField] [Range(0f, 1f)] private float airControl = 1f;
    
    [Tooltip("Blocca il cursore all'avvio")]
    [SerializeField] private bool lockCursorOnStart = true;
    
    [Tooltip("Layer da considerare come terreno")]
    [SerializeField] private LayerMask groundMask = 1;

    // Variabili private
    private CharacterController controller;
    private Vector3 velocity;
    private Vector3 currentVelocity;
    private float xRotation = 0f;
    private bool isGrounded;
    private int currentJumps;
    private bool isCrouching;
    private float currentHeight;
    private Vector2 mouseDelta, mouseDeltaVelocity;
    
    private bool wasLocked;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        currentHeight = standingHeight;
        controller.height = currentHeight;
        
        if (lockCursorOnStart && !InputBlocked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    /// <summary>True mentre è aperto un menu (UIKit): niente movimento né visuale.</summary>
    public static bool InputBlocked;
    [System.NonSerialized] public bool Seduto; // panchina o sedia: fermo, con la vista abbassata

    private void Update()
    {
        if (InputBlocked) { wasLocked=false; return; }
        if (Seduto && !controller.enabled) { HandleMouseLook(); return; } // seduto al suo posto: si guarda attorno
        HandleGroundCheck();
        HandleMouseLook();
        HandleMovement();
        HandleJump();
        HandleCrouch();
        
        // Blocca cursore con click
        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void HandleGroundCheck()
    {
        // Check se il personaggio è a terra
        Vector3 spherePosition = transform.TransformPoint(controller.center) - Vector3.up*(controller.height*.5f-controller.radius+.05f);
        isGrounded = Physics.CheckSphere(spherePosition, controller.radius, groundMask, QueryTriggerInteraction.Ignore);
        
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // Piccola forza per mantenere il personaggio attaccato al terreno
            currentJumps = 0;
        }
    }

    private int ignoreLookThrough;

    public void ResetView()
    {
        xRotation = 0f;
        if (cameraTransform) cameraTransform.localRotation = Quaternion.identity;
        currentVelocity = velocity = Vector3.zero;
        mouseDelta = mouseDeltaVelocity = Vector2.zero;
        wasLocked=false;
        // Il primo delta dopo il blocco del cursore può includere il movimento nel menu.
        ignoreLookThrough = Time.frameCount + 1;
    }

    private void HandleMouseLook()
    {
        if (!Application.isFocused || Cursor.lockState != CursorLockMode.Locked)
        {
            wasLocked=false;
            return;
        }
        if (!wasLocked || Time.frameCount <= ignoreLookThrough) { wasLocked=true; return; }
        mouseDelta = Vector2.SmoothDamp(mouseDelta, new Vector2(
            Input.GetAxis("Mouse X") * mouseSensitivityX,
            Input.GetAxis("Mouse Y") * mouseSensitivityY * Opzioni.VersoY) * Opzioni.Sensibilita, ref mouseDeltaVelocity, 1f / lookSmoothing);

        // Rotazione orizzontale del corpo
        transform.Rotate(Vector3.up * mouseDelta.x);

        // Rotazione verticale della camera
        xRotation -= mouseDelta.y;
        xRotation = Mathf.Clamp(xRotation, -maxLookUpAngle, maxLookDownAngle);

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }
    }

    private void HandleMovement()
    {
        // Input movimento
        float horizontal = Tasti.Asse(Azione.Sinistra, Azione.Destra);
        float vertical = Tasti.Asse(Azione.Indietro, Azione.Avanti);
        
        Vector3 move = transform.right * horizontal + transform.forward * vertical;
        move.Normalize();

        // Determina velocità target
        float targetSpeed = walkSpeed;
        if (Tasti.Tenuto(Azione.Corri) && !isCrouching)
            targetSpeed = runSpeed;
        if (Time.time < Paura && !isCrouching) targetSpeed = runSpeed * 1.8f;
        else if (isCrouching)
            targetSpeed = crouchSpeed;

        if (Regia.InScena) targetSpeed = 1.3f; // nel prologo si passeggia
        if (Seduto) targetSpeed = 0;

        // Applica controllo aereo ridotto
        if (!isGrounded)
            targetSpeed *= airControl;

        // Accelerazione smooth
        Vector3 targetVelocity = move * targetSpeed;
        float acceleration = move.magnitude > 0 ? accelerationTime : decelerationTime;
        
        currentVelocity = Vector3.Lerp(
            currentVelocity, 
            targetVelocity, 
            Time.deltaTime / acceleration
        );

        // Applica movimento
        velocity.y += gravity * Time.deltaTime;
        controller.Move((currentVelocity+velocity)*Time.deltaTime);
    }

    private void HandleJump()
    {
        if (!Regia.InScena && Tasti.Giu(Azione.Salta) && (isGrounded || currentJumps < maxJumps))
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            currentJumps++;
        }
    }

    private void HandleCrouch()
    {
        if (!enableCrouch) return;

        if (Seduto || Tasti.Tenuto(Azione.Abbassati))
        {
            isCrouching = true;
        }
        else if (isCrouching)
        {
            // Check se c'è spazio per alzarsi
            if (CanStandUp())
            {
                isCrouching = false;
            }
        }

        // Smooth transition altezza
        float targetHeight = isCrouching ? crouchHeight : standingHeight;
        currentHeight = Mathf.Lerp(currentHeight, targetHeight, Time.deltaTime * crouchSpeed_transition);
        controller.height = currentHeight;
        
        // Aggiusta centro del controller
        controller.center = new Vector3(0, currentHeight / 2, 0);
    }

    private bool CanStandUp()
    {
        // Raycast per verificare se c'è spazio sopra la testa
        float checkDistance = standingHeight - crouchHeight + 0.2f;
        Vector3 start = transform.position + Vector3.up * crouchHeight;
        
        return !Physics.Raycast(start, Vector3.up, checkDistance, groundMask, QueryTriggerInteraction.Ignore);
    }

    // Metodi pubblici per modificare valori runtime
    public void SetMouseSensitivity(float sensitivity)
    {
        mouseSensitivityX = sensitivity;
        mouseSensitivityY = sensitivity;
    }

    public void SetCamera(Transform cam)
    {
        cameraTransform = cam;
    }

    public void SetWalkSpeed(float speed)
    {
        walkSpeed = speed;
    }

    public void SetRunSpeed(float speed)
    {
        runSpeed = speed;
    }

    // Gizmos per debug
    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;
        
        // Visualizza ground check sphere
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Vector3 spherePosition = transform.position - new Vector3(0, controller.height / 2 - controller.radius + 0.1f, 0);
        Gizmos.DrawWireSphere(spherePosition, controller.radius);
    }
    
}
