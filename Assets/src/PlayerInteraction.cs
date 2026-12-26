using UnityEngine;

/// <summary>
/// Simple and robust player interaction system for grabbing, placing, and throwing items
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform holdPosition;

    [Header("Interaction Settings")]
    public float grabDistance = 3f;
    public float placeDistance = 3f;

    [Header("Physics")]
    public float throwForce = 10f;
    public float throwUpForce = 2f;
    public float rotationSpeed = 100f;

    [Header("Preview")]
    public bool showPreview = true;
    public Material previewMaterial;
    public Color validColor = new Color(0f, 1f, 0f, 0.5f);
    public Color invalidColor = new Color(1f, 0f, 0f, 0.5f);

    [Header("Layers")]
    public LayerMask itemLayer;
    public LayerMask placementLayer; // What surfaces can we place on

    [Header("Debug")]
    public bool debugMode = false;

    // Private
    private ShopItem heldItem;
    private GameObject previewObject;
    private Material ghost;
    private float currentRotation = 0f;
    private bool canPlace = false;
    private Vector3 targetPlacePosition;
    private Quaternion targetPlaceRotation;

    void Start()
    {
        // Migra le tinte predefinite della scena mantenendo quelle personalizzate.
        if(validColor==new Color(0,1,0,.5f)) validColor=new Color(.65f,.91f,.74f,.60f);
        if(invalidColor==new Color(1,0,0,.5f)) invalidColor=new Color(1f,.43f,.27f,.64f);
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (holdPosition == null)
        {
            GameObject holdPoint = new GameObject("HoldPosition");
            holdPosition = holdPoint.transform;
            holdPosition.SetParent(playerCamera.transform);
            holdPosition.localPosition = new Vector3(0.3f, -0.3f, 0.5f);
        }

        // Setup layers if not set
        if (itemLayer == 0)
            itemLayer = LayerMask.GetMask("ShopItem");
        
        if (placementLayer == 0)
            placementLayer = ~0; // Everything
    }

    /// <summary>L'Interactable che il giocatore sta guardando (per il prompt a schermo).</summary>
    public static Interactable Looking;

    void Update()
    {
        if (FPSController.InputBlocked) return;
        Looking = FindInteractable();
        if (heldItem != null && Looking != null && !Looking.UsabileConOggetto) Looking = null;

        // Handle input first
        HandleInput();

        // Then update state based on what we're holding
        if (heldItem != null && heldItem.isBeingHeld)
        {
            HandleHeldItem();
        }
        else if (heldItem == null)
        {
            if (!ReferenceEquals(heldItem, null)) CleanupAfterRelease(); // consegnata dalle mani: via anche l'anteprima
            CheckForGrabbableItems();
        }
    }

    /// <summary>
    /// Check for items in front of player
    /// </summary>
    void CheckForGrabbableItems()
    {
        if (debugMode && FindGrabbable(playerCamera, grabDistance) != null)
        {
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Debug.DrawRay(ray.origin, ray.direction * grabDistance, Color.green);
        }
    }

    /// <summary>
    /// Handle item currently held
    /// </summary>
    void HandleHeldItem()
    {
        if (heldItem == null) return;

        // CRITICAL: Only move item if it's actually being held (not just placed)
        if (!heldItem.isBeingHeld)
        {
            // Item was placed, don't move it
            return;
        }

        // Keep item at hold position
        heldItem.transform.position = holdPosition.position;
        heldItem.transform.rotation = holdPosition.rotation * Quaternion.Euler(0f, currentRotation, 0f);

        // Check where we can place
        CheckPlacement();
    }

    /// <summary>
    /// Check valid placement position
    /// </summary>
    void CheckPlacement()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit hit;

        var box=heldItem.GetComponent<BoxCollider>();
        var half=box.size*.5f;
        bool surface=Physics.Raycast(ray,out hit,placeDistance,placementLayer,QueryTriggerInteraction.Ignore);
        var slot=ShelfGeometry.Aim(ray,surface?hit.distance+.025f:placeDistance,half.y);
        if (slot || surface && hit.normal.y>.95f && !hit.collider.GetComponent<ShopItem>())
        {
            targetPlacePosition = (slot ? slot.position : hit.point) + Vector3.up*(half.y+.001f);
            targetPlaceRotation = (slot ? slot.rotation : Quaternion.identity)*Quaternion.Euler(0f,currentRotation,0f);
            
            // Check if position is valid (not overlapping other objects)
            canPlace = !Physics.CheckBox(targetPlacePosition,half*.995f,targetPlaceRotation,~0,QueryTriggerInteraction.Ignore)
                && !Mezzo.Pieno(targetPlacePosition); // cassone e portapacchi hanno una capienza
            
            if (showPreview)
            {
                ShowPreview(targetPlacePosition, targetPlaceRotation, canPlace);
            }

            if (debugMode && canPlace)
            {
                Debug.DrawLine(playerCamera.transform.position, targetPlacePosition, Color.green);
            }
        }
        else
        {
            canPlace = false;
            HidePreview();
        }
    }

    /// <summary>
    /// Handle player input
    /// </summary>
    void HandleInput()
    {
        // Grab
        if (Tasti.Giu(Azione.Usa))
        {
            if (heldItem == null && TryGrabItem()) Fumetto.Usato();
            else if (Looking != null && Looking.GetComponentInParent<VillageFigure>() && Fumetto.Prosegue()) { }
            else if (Looking != null && Looking.CanInteract)
            {
                Braccia.Fai(Looking.Gesto, lookPoint); // prima: Interact può scegliere un gesto più preciso
                Looking.Interact();
            }
        }

        // Place
        if (Tasti.Giu(Azione.Posa) && heldItem != null)
        {
            if (canPlace)
                PlaceItem();
        }

        // Throw
        if (Tasti.Giu(Azione.Lancia) && heldItem != null)
        {
            ThrowItem();
        }

        // Rotate
        if (Tasti.Tenuto(Azione.Ruota) && heldItem != null)
        {
            currentRotation += rotationSpeed * Time.deltaTime;
        }

        // Set price
        if (Tasti.Giu(Azione.Prezzo))
        {
            var item = heldItem ? heldItem : FindGrabbable(playerCamera, grabDistance);
            if (item) PriceUI.ShowPriceMenu?.Invoke(item, item.GetSuggestedPrice());
        }

        // Scarto del fresco andato
        if (Tasti.Giu(Azione.Butta) && heldItem != null && heldItem.Freschezza != Freschezza.Buono)
        {
            GameState.Current.Cassa.Scarti += TruckOrders.UnitCost(heldItem.Product);
            UIKit.Toast($"{heldItem.itemName} buttato.", 2f);
            Suono.Fai("mani/butta");
            Destroy(heldItem.gameObject);
            Braccia.Fai(Gesto.Lancia);
            CleanupAfterRelease();
        }
    }

    /// <summary>
    /// Try to grab an item
    /// </summary>
    /// <summary>
    /// Oggetto afferrabile al centro dello schermo, con linea di vista: il primo collider solido colpito
    /// (non trigger) deve essere l'oggetto o un suo figlio, altrimenti un muro/scaffale lo copre. Usato da presa e prompt.
    /// </summary>
    public static ShopItem FindGrabbable(Camera cam, float range)
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(ray, out var hit, range, ~0, QueryTriggerInteraction.Ignore)) return null;
        var item = hit.collider.GetComponentInParent<ShopItem>();
        return item && !item.isBeingHeld ? item : null;
    }

    bool TryGrabItem()
    {
        ShopItem item = FindGrabbable(playerCamera, grabDistance);
        if (item != null)
        {
            GrabItem(item);
            return true;
        }

        if (debugMode)
            Debug.Log("No item found to grab");
        return false;
    }

    Vector3 lookPoint;

    Interactable FindInteractable()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, grabDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return null; // niente "Ignore Raycast": barriere invisibili dell'area giocabile
        lookPoint = hit.point;
        return hit.collider.GetComponentInParent<Interactable>();
    }

    /// <summary>
    /// Grab an item
    /// </summary>
    internal void GrabItem(ShopItem item)
    {
        Braccia.Fai(Gesto.Prendi, item.transform.position);
        Suono.Fai("mani/prendi_" + Suono.Materiale(item.Product), item.transform.position);
        heldItem = item;
        currentRotation = 0f;
        
        item.transform.SetParent(holdPosition);
        item.transform.localPosition = Vector3.zero;
        item.transform.localRotation = Quaternion.identity;
        
        item.OnGrab();

        if (debugMode)
            Debug.Log($"Grabbed: {item.itemName}");
    }

    /// <summary>
    /// Place the held item
    /// </summary>
    void PlaceItem()
    {
        if (heldItem == null || !canPlace) return;

        // Store references
        ShopItem itemToPlace = heldItem;
        Vector3 placePos = targetPlacePosition;
        Quaternion placeRot = targetPlaceRotation;

        if (debugMode)
        {
            Debug.Log($"=== PLACING ITEM ===");
            Debug.Log($"Item: {itemToPlace.itemName}");
            Debug.Log($"Current position: {itemToPlace.transform.position}");
            Debug.Log($"Target position: {placePos}");
            Debug.Log($"Target rotation: {placeRot.eulerAngles}");
        }

        Braccia.Fai(Gesto.Posa, placePos);

        // STEP 1: Clear held item FIRST so Update() doesn't move it
        heldItem = null;

        // STEP 2: Remove from parent immediately
        itemToPlace.transform.SetParent(null);

        // STEP 3: Force position and rotation to target
        itemToPlace.transform.position = placePos;
        itemToPlace.transform.rotation = placeRot;
        
        // STEP 4: Call OnPlace to set physics state
        itemToPlace.OnPlace();
        var materiale = Suono.Materiale(itemToPlace.Product);
        Suono.Fai("mani/posa_" + (materiale == "sacchetto" || materiale == "fresco" ? "morbido" : materiale), placePos, 1, 6);

        // STEP 5: Force position again after OnPlace (in case physics moved it)
        itemToPlace.transform.position = placePos;
        itemToPlace.transform.rotation = placeRot;

        // STEP 6: Use coroutine to force position in next frame as safety measure
        StartCoroutine(EnsurePlacementPosition(itemToPlace, placePos, placeRot));

        if (debugMode)
        {
            Debug.Log($"Final position: {itemToPlace.transform.position}");
            Debug.Log($"===================");
        }

        // Cleanup
        HidePreview();
        DestroyPreview();
        canPlace = false;
        currentRotation = 0f;
    }

    /// <summary>
    /// Ensures item stays at placement position for a few frames
    /// </summary>
    System.Collections.IEnumerator EnsurePlacementPosition(ShopItem item, Vector3 targetPos, Quaternion targetRot)
    {
        // Wait for end of frame
        yield return new WaitForEndOfFrame();

        // Force position for 3 frames to be absolutely sure
        for (int i = 0; i < 3; i++)
        {
            if (item != null && item.isPlaced)
            {
                item.transform.position = targetPos;
                item.transform.rotation = targetRot;

                if (debugMode && i == 0)
                {
                    Debug.Log($"[Frame {i}] Enforced position: {item.transform.position}");
                }
            }
            yield return null;
        }

        if (debugMode)
        {
            Debug.Log($"Placement secured at: {item.transform.position}");
        }
    }

    /// <summary>
    /// Throw the held item
    /// </summary>
    void ThrowItem()
    {
        if (heldItem == null) return;

        heldItem.transform.SetParent(null);
        
        Vector3 throwDirection = playerCamera.transform.forward;
        Vector3 throwVelocity = throwDirection * throwForce + Vector3.up * throwUpForce;
        
        heldItem.OnThrow(throwVelocity);
        Suono.Fai("mani/lancia");
        Braccia.Fai(Gesto.Lancia);

        if (debugMode)
            Debug.Log($"Threw: {heldItem.itemName}");

        CleanupAfterRelease();
    }

    /// <summary>
    /// Cleanup after releasing item
    /// </summary>
    void CleanupAfterRelease()
    {
        HidePreview();
        DestroyPreview();
        heldItem = null;
        canPlace = false;
        currentRotation = 0f;
    }

    /// <summary>
    /// Show placement preview
    /// </summary>
    void ShowPreview(Vector3 position, Quaternion rotation, bool isValid)
    {
        if (heldItem == null) return;

        // Create preview if needed
        if (previewObject == null)
        {
            CreatePreviewObject();
        }

        if (previewObject != null)
        {
            previewObject.SetActive(true);
            previewObject.transform.position = position;
            previewObject.transform.rotation = rotation;

            ghost.color=isValid ? validColor : invalidColor;
        }
    }

    /// <summary>
    /// Hide preview
    /// </summary>
    void HidePreview()
    {
        if (previewObject != null)
            previewObject.SetActive(false);
    }

    /// <summary>
    /// Create preview object
    /// </summary>
    void CreatePreviewObject()
    {
        if (heldItem == null) return;

        previewObject = new GameObject("Preview");

        if (!ghost)
            ghost=previewMaterial && previewMaterial.shader.name!="Standard"
                ? new Material(previewMaterial) : new Material(Resources.Load<Shader>("CanoloShaders/Placement"));

        // Copy mesh structure
        MeshFilter[] meshes = heldItem.GetComponentsInChildren<MeshFilter>();
        foreach (MeshFilter mf in meshes)
        {
            if (mf.sharedMesh == null) continue;

            GameObject part = new GameObject(mf.name);
            part.transform.SetParent(previewObject.transform,false);
            part.transform.localPosition = heldItem.transform.InverseTransformPoint(mf.transform.position);
            part.transform.localRotation = Quaternion.Inverse(heldItem.transform.rotation)*mf.transform.rotation;
            part.transform.localScale = mf.transform.lossyScale;

            MeshFilter newMf = part.AddComponent<MeshFilter>();
            newMf.sharedMesh = mf.sharedMesh;

            MeshRenderer newMr = part.AddComponent<MeshRenderer>();
            newMr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Material[] mats = new Material[mf.sharedMesh.subMeshCount];
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = ghost;
            }
            newMr.sharedMaterials = mats;
        }

        previewObject.SetActive(false);
    }

    void OnDestroy()
    {
        DestroyPreview();
        if(ghost) Destroy(ghost);
    }

    /// <summary>
    /// Destroy preview object
    /// </summary>
    void DestroyPreview()
    {
        if (previewObject != null)
        {
            Destroy(previewObject);
            previewObject = null;
        }
    }

    /// <summary>Toglie di mano il prodotto e lo fa sparire (mangiato, regalato).</summary>
    internal void Consuma()
    {
        if (heldItem == null) return;
        heldItem.gameObject.SetActive(false);
        Destroy(heldItem.gameObject);
        CleanupAfterRelease();
    }

    /// <summary>
    /// Check if holding an item
    /// </summary>
    public bool IsHoldingItem()
    {
        return heldItem != null;
    }

    /// <summary>
    /// Get held item
    /// </summary>
    public ShopItem GetHeldItem()
    {
        return heldItem;
    }

    /// <summary>
    /// Can place at current position
    /// </summary>
    public bool CanPlace()
    {
        return canPlace;
    }

    void OnDrawGizmos()
    {
        if (!debugMode || playerCamera == null) return;

        // Draw grab range
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(ray.origin, ray.origin + ray.direction * grabDistance);
    }
}
