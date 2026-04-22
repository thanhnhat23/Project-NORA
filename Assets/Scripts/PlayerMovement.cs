using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    // Cong thuc Euler: F = m * a 
    [Header("Player Movement Settings")]
    [SerializeField] float moveSpeed = 8f; // Van toc (v)
    [SerializeField] float acceleration = 50f; // Gia toc (a)
    [SerializeField] float deceleration = 50f; // Gia toc giam toc (a)
    [SerializeField] float airAcceleration = 40f; // Gia toc khi o tren khong (a)
    [SerializeField] float airDeceleration = 30f; // Gia toc giam toc khi o tren khong (a)

    [Header("Advanced Movement")]
    [SerializeField] bool useAccelerationCurves = true; // Cho phep su dung AnimationCurve de dieu chinh gia toc va giam toc theo van toc hien tai de tao cam giac di chuyen mem mai hon, neu khong su dung thi se su dung gia tri acceleration va deceleration thuc te
    [SerializeField] AnimationCurve accelerationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Curve de dieu chinh gia toc theo van toc hien tai, truc x la ti le van toc hien tai so voi van toc toi da (0 nghia la van toc hien tai la 0, 1 nghia la van toc hien tai bang van toc toi da), truc y la he so gia toc duoc ap dung (0 nghia la khong tang toc, 1 nghia la tang toc day du)
    [SerializeField] AnimationCurve decelerationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Curve de dieu chinh giam toc theo van toc hien tai, truc x la ti le van toc hien tai so voi van toc toi da (0 nghia la van toc hien tai la 0, 1 nghia la van toc hien tai bang van toc toi da), truc y la he so giam toc duoc ap dung (0 nghia la khong giam toc, 1 nghia la giam toc day du)
    [SerializeField] float accelerationTime = 0.3f; // Thoi gian can de tang toc tu 0 den day du (v / a) de tinh toan he so gia toc tu curve
    [SerializeField] float decelerationTime = 0.2f; // Thoi gian can de giam toc tu day du den 0 (v / a) de tinh toan he so giam toc tu curve
    
    [Header("Advanced Air Control")]
    [Range(0f, 1f)]
    [SerializeField] float airControlFactor = 0.9f; // He so dieu khien tren khong, 0 nghia la khong the dieu khien tren khong, 1 nghia la dieu khien tren khong day du, 0.9f nghia la dieu khien tren khong giam 10% hieu qua so voi tren mat dat
    [SerializeField] bool reduceOpposingAirControl = true; // Giam hieu qua dieu khien tren khong khi di chuyen nguoc chieu voi huong dang di chuyen hien tai de tao cam giac dieu khien tren khong thuc su day du nhung van co the dieu khien duoc, neu khong giam thi se su dung airControlFactor day du cho tat ca cac huong di chuyen tren khong

    [Header("Player Jump Settings")]
    [SerializeField] float jumpHeight = 4f; // Do cao toi da cua nhay
    [SerializeField] float jumpTimeToApex = 0.4f; // Thoi diem dat den diem cao nhat cua cu nhay ( anh huong den trong luc )
    [SerializeField] float coyoteTime = 0.1f; // Khoang thoi gian sau khi roi khoi mat dat van co the nhay duoc
    [SerializeField] float jumpBufferTime = 0.1f; // Khoang thoi gian truoc khi dap dat ma van co the nhay duoc
    [SerializeField] bool allowDoubleJump = false;
    [SerializeField] bool allowVariableJumpHeight = true; // Cho phep dieu chinh do cao nhay bang cach tha phim nhay som hon khi dang bay

    [Range(0.1f, 1f)]
    [SerializeField] float jumpCutoffFactor = 0.5f;  // He so giam do cao nhay khi tha phim nhay som hon (0.5f nghia la giam 50% do cao nhay)

    [Header("Physics Settings")]
    [SerializeField] float gravityScale = 1f; // He so trong luc
    [SerializeField] float fallGravityScale = 1.5f; // He so trong luc khi roi xuong
    [SerializeField] float maxFallSpeed = 20f; // Toc do roi xuong toi da
    
    [Header("Ground Detection Settings")]
    [SerializeField] LayerMask groundLayerMask = 1; // Layer mask de xac dinh nhung vat the duoc xem la mat dat (1 << 0 nghia la layer 0, 1 << 1 nghia la layer 1, v.v.)
    [SerializeField] float groundCheckDistance = 0.1f; // Khoang cach tu player den mat dat de xac dinh xem player co dang o tren mat dat hay khong (0.1f nghia la 10% chieu cao cua player)
    
    [Range(1, 5)]
    [SerializeField] int groundCheckRayCount = 3; // So luong tia raycast duoc su dung de kiem tra mat dat (3 nghia la 3 tia raycast duoc su dung de kiem tra mat dat, 5 nghia la 5 tia raycast duoc su dung de kiem tra mat dat, v.v.)

    [Range(0f, 90f)]
    [SerializeField] float maxGroundAngle = 45f; // Goc doc toi da cua mat dat de player co the di chuyen tren do doc (45f nghia la player co the di chuyen tren do doc co goc toi da la 45 do)

    [Header("Debug Settings")]
    [SerializeField] bool showDebugRays = true;
    // Components references
    [HideInInspector] public Rigidbody2D rb;
    [HideInInspector] public BoxCollider2D bc;
    [HideInInspector] public Vector2 velocity;
    [HideInInspector] public bool isGrounded;
    [HideInInspector] public bool wasGrounded;

    // Theo doi trang thai di chuyen
    private float currentAccelerationTime; // Dem thoi gian dang tang toc lien tuc de tinh toan he so gia toc tu curve, reset khi ngung tang toc hoac khi dat van toc toi da
    private float currentDecelerationTime; // Dem thoi gian dang giam toc lien tuc de tinh toan he so giam toc tu curve, reset khi ngung giam toc hoac khi dat van toc 0
    private bool wasAccelerating; // Theo doi xem co dang tang toc hay khong de reset currentAccelerationTime khi ngung tang toc

    // Theo doi trang thai nhay
    private float coyoteTimeCounter; // Dem nguoc coyote time sau khi roi khoi mat dat
    private float jumpBufferCounter; // Dem nguoc jump buffer sau khi nhan phim nhay truoc khi dap dat
    private bool hasDoubleJump; // Theo doi trang thai double jump, chi con true khi con duoc su dung

    // Theo doi input
    [HideInInspector] private float horizontal;
    [HideInInspector] public Vector2 moveInput;
    [HideInInspector] public bool jumpInput;
    [HideInInspector] public bool jumpInputPressed;
    [HideInInspector] public bool jumpInputReleased;

    // Tinh toan vat ly
    private float gravity;
    private float jumpVelocity;

    // Xu li su kien ben ngoai
    public System.Action onJump;
    public System.Action onLand;
    public System.Action onTakeDamage;

    private Animator anm;

    protected virtual void Awake()
    {
        InitializeComponents();
        CalculatePhysics();
        ConfigureRigidbody();
        anm = GetComponent<Animator>();
    }

    protected virtual void InitializeComponents()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (bc == null) bc = GetComponent<BoxCollider2D>();
        LayerMask defaultLayerMask = LayerMask.GetMask("Ground");
    }

    protected virtual void CalculatePhysics()
    {
        // g = -(2 * h) / t^2
        gravity = -(2 * jumpHeight) / Mathf.Pow(jumpTimeToApex, 2); // Tinh toan trong luc can thiet de dat den diem cao nhat cua cu nhay trong thoi gian jumpTimeToApex

        // v = |g| * t
        jumpVelocity = Mathf.Abs(gravity) * jumpTimeToApex; // Tinh toan van toc nhay can thiet de dat den diem cao nhat cua cu nhay trong thoi gian jumpTimeToApex
    }

    protected virtual void ConfigureRigidbody()
    {
        rb.freezeRotation = true; // Khoa xoay cua Rigidbody2D de tranh bi xoay khi di chuyen
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // Chon che do phat hien va cham lien tuc de tranh bi xuyen vat khi di chuyen nhanh
        rb.interpolation = RigidbodyInterpolation2D.Interpolate; // Chon che do noi suy de di chuyen mem mai hon
        rb.gravityScale = 0;
    }

    protected virtual void Update()
    {
        UpdateGroundedState();
        UpdateTimers();

        if (showDebugRays) DrawDebugInformation();
    }

    protected virtual void FixedUpdate()
    {
        velocity = rb.linearVelocity; // Cap nhat van toc hien tai tu Rigidbody2D truoc khi tinh toan cac luc de di chuyen va nhay

        ApplyMovement(); // Di chuyen goc
        // ApplyAdvancedMovement(); // Di chuyen nang cao
        ApplyGravity();
        ApplyJump();

        rb.linearVelocity = velocity; // Ap dung van toc moi tinh toan duoc cho Rigidbody2D

        if (moveInput.x > 0.01f)
            transform.localScale = new Vector3(5, 5, 1);
        else if (moveInput.x < -0.01f)
            transform.localScale = new Vector3 (-5, 5, 1);

        anm.SetFloat("xVelocity", Mathf.Abs(velocity.x));
        anm.SetFloat("yVelocity", velocity.y);

        anm.SetBool("isJump", velocity.y > 0.1f && !isGrounded);
    }

    protected virtual void UpdateGroundedState()
    {
        wasGrounded = isGrounded;
        isGrounded = IsGrounded();

        if (isGrounded && !wasGrounded) {
            hasDoubleJump = allowDoubleJump; // Reset double jump khi dat dat
            onLand?.Invoke();
        }
    }

    protected virtual void UpdateTimers()
    {
        if (isGrounded) {
            coyoteTimeCounter = coyoteTime; // Reset coyote time khi dat dat
        } else {
            coyoteTimeCounter -= Time.deltaTime; // Giam coyote time khi roi khoi mat dat
        }

        if (jumpBufferCounter > 0) {
            jumpBufferCounter -= Time.deltaTime; // Giam jump buffer khi chua su dung
        }

        jumpInputPressed = false; // Reset jump input pressed sau khi da xu ly trong FixedUpdate
        jumpInputReleased = false; // Reset jump input released sau khi da xu ly trong FixedUpdate
    }

        protected virtual void ApplyAdvancedMovement()
    {
        if (useAccelerationCurves)
        {
            ApplyMovementWithCurves();
        } else
        {
            ApplyMovement();
        }
    }

    private void ApplyMovementWithCurves()
    {
        float targetVelocityX = moveInput.x * moveSpeed;
        float currentVelocityX = velocity.x;

        if (!isGrounded && reduceOpposingAirControl)
        {
            bool oppsingMomentum = (Mathf.Sign(targetVelocityX) != Mathf.Sign(currentVelocityX)) && !Mathf.Approximately(currentVelocityX, 0f);

            if (oppsingMomentum)
            {
                targetVelocityX *= airControlFactor * 0.5f; // Giam hieu qua dieu khien tren khong khi di chuyen nguoc chieu voi huong dang di chuyen hien tai de tao cam giac dieu khien tren khong thuc su day du nhung van co the dieu khien duoc
            } else
            {
                targetVelocityX *= airControlFactor; // Ap dung he so dieu khien tren khong cho tat ca cac huong di chuyen tren khong
            }
        }

        bool accelerating = !Mathf.Approximately(targetVelocityX, 0) && (Mathf.Sign(targetVelocityX) == Mathf.Sign(currentVelocityX) || Mathf.Approximately(currentVelocityX, 0f));

        if (accelerating != wasAccelerating)
        {
            currentAccelerationTime = 0f; // Reset thoi gian dang tang toc khi bat dau tang toc
            currentDecelerationTime = 0f; // Reset thoi gian dang giam toc khi bat dau tang toc
        }
        wasAccelerating = accelerating;

        if (accelerating && !Mathf.Approximately(targetVelocityX, 0))
        {
            currentAccelerationTime += Time.fixedDeltaTime;
            float normalizedTime = Mathf.Clamp01(currentAccelerationTime / accelerationTime);
            float curveValue = accelerationCurve.Evaluate(normalizedTime);

            float baseAcceleration = isGrounded ? acceleration : airAcceleration;
            float actualAcceleration = baseAcceleration * curveValue;
            
            velocity.x = Mathf.MoveTowards(currentVelocityX, targetVelocityX, actualAcceleration * Time.fixedDeltaTime);
        } else
        {
            currentDecelerationTime += Time.fixedDeltaTime;
            float normalizedTime = Mathf.Clamp01(currentDecelerationTime / decelerationTime);
            float curveValue = decelerationCurve.Evaluate(normalizedTime);

            float baseDeceleration = isGrounded ? deceleration : airDeceleration;
            float actualDeceleration = baseDeceleration * curveValue;

            if (!Mathf.Approximately(targetVelocityX, 0))
            {
                velocity.x = Mathf.MoveTowards(currentVelocityX, targetVelocityX, actualDeceleration * Time.fixedDeltaTime);
            } else
            {
                velocity.x = Mathf.MoveTowards(currentVelocityX, 0, actualDeceleration * Time.fixedDeltaTime);
            }
        }
    }

    public float GetCurrentMovementEffectiveness()
    {
        if (!isGrounded)
        {
            bool oppsingMomentum = reduceOpposingAirControl && (Mathf.Sign(moveInput.x) != Mathf.Sign(velocity.x)) && !Mathf.Approximately(velocity.x, 0f);

            return oppsingMomentum ? airControlFactor * 0.5f : airControlFactor; // Tra ve he so dieu khien tren khong hien tai, giam hieu qua khi di chuyen nguoc chieu voi huong dang di chuyen hien tai de tao cam giac dieu khien tren khong thuc su day du nhung van co the dieu khien duoc
        }

        return 1f; // Tra ve he so dieu khien tren mat dat, luon luon day du
    }

    protected virtual void ApplyMovement()
    {
        float targetVelocityX = moveInput.x * moveSpeed;
        float currentVelocityX = velocity.x;

        float accel = isGrounded ? acceleration : airAcceleration; // Gia toc tren mat dat va tren khong
        float decel = isGrounded ? deceleration : airDeceleration; // Gia toc giam toc tren mat dat va tren khong

        // Xac dinh xem co dang tang toc hay giam toc de su dung gia toc phu hop, neu dang tang toc thi su dung gia toc tang toc, neu dang giam toc thi su dung gia toc giam toc
        bool accelerating = (Mathf.Sign(targetVelocityX) == Mathf.Sign(currentVelocityX) || Mathf.Approximately(currentVelocityX, 0f));

        float rate = accelerating ? accel : decel;

        if (!Mathf.Approximately(targetVelocityX, 0))
        {
            velocity.x = Mathf.MoveTowards(currentVelocityX, targetVelocityX, rate * Time.fixedDeltaTime);
        } else
        {
            velocity.x = Mathf.MoveTowards(currentVelocityX, 0, rate * Time.fixedDeltaTime);
        }
    }

    protected virtual void ApplyGravity()
    {
        float gravityMultiplier = velocity.y > 0 ? gravityScale : fallGravityScale; // Ap dung he so trong luc khac nhau khi nhay len va roi xuong de tao cam giac nhay len manh hon va roi xuong nhanh hon

        velocity.y += gravity * gravityMultiplier * Time.fixedDeltaTime;

        if (velocity.y < -maxFallSpeed)
        {
            velocity.y = -maxFallSpeed; // Gioi han toc do roi xuong toi da de tranh bi roi xuong qua nhanh va mat kiem soat
        }
    }

    protected virtual void ApplyJump()
    {
        bool canJump = (coyoteTimeCounter > 0) || (allowDoubleJump && hasDoubleJump);
        bool wantsToJump = jumpBufferCounter > 0;

        if (canJump && wantsToJump)
        {
            if (coyoteTimeCounter > 0)
            {
                velocity.y = jumpVelocity; // Dat van toc nhay khi su dung coyote time
                coyoteTimeCounter = 0; // Reset coyote time sau khi su dung
                onJump?.Invoke();
            }
            else if (allowDoubleJump && hasDoubleJump)
            {
                velocity.y = jumpVelocity; // Dat van toc nhay khi su dung double jump
                hasDoubleJump = false; // Tieu hao double jump sau khi su dung
                onJump?.Invoke();
            }

            jumpBufferCounter = 0; // Reset jump buffer sau khi su dung

            if (allowVariableJumpHeight && jumpInputReleased && velocity.y > 0)
            {
                velocity.y = Mathf.MoveTowards(velocity.y, 0, (1 - jumpCutoffFactor) * jumpVelocity * Time.fixedDeltaTime * 10f);
                // velocity.y *= jumpCutoffFactor; // Giam do cao nhay khi tha phim nhay som hon
                jumpInputReleased = false; // Reset jump input released sau khi da xu ly
            }
        }
    }

    protected virtual bool IsGrounded()
    {
        Bounds bounds = bc.bounds;
        float rayLength = groundCheckDistance;

        for (int i = 0; i < groundCheckRayCount; i++)
        {
            float lerpFactor = groundCheckRayCount == 1 ? 0.5f : (float)i / (groundCheckRayCount - 1); // Tinh toan he so noi suy de phan chia dong deu cho cac tia raycast, neu chi co 1 tia raycast thi dat lerpFactor la 0.5f de dat tia raycast o giua

            Vector2 rayOrigin = new Vector2(
                Mathf.Lerp(bounds.min.x + 0.1f, bounds.max.x - 0.1f, lerpFactor),
                bounds.min.y
            );

            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayLength, groundLayerMask);

            if (hit.collider != null)
            {
                float surfaceAngle = Vector2.Angle(hit.normal, Vector2.up);

                if (surfaceAngle <= maxGroundAngle)
                {
                    return true; // Neu tim thay mat dat hop le thi ket thuc ham ngay
                }
            }
        }
        
        return false;
    }

    protected virtual void DrawDebugInformation()
    {
        if (!Application.isPlaying) return;

        Bounds bounds = bc.bounds;

        for (int i = 0; i < groundCheckRayCount; i++)
        {
            float lerpFactor = groundCheckRayCount == 1 ? 0.5f : (float)i / (groundCheckRayCount - 1);

            Vector2 rayOrigin = new Vector2(
                Mathf.Lerp(bounds.min.x + 0.1f, bounds.max.x - 0.1f, lerpFactor),
                bounds.min.y
            );

            Color rayColor = IsGrounded() ? Color.green : Color.red;
            Debug.DrawRay(rayOrigin, Vector2.down * groundCheckDistance, rayColor);
        }

        Debug.DrawRay(transform.position, velocity * 0.1f, Color.blue); // Ve tia ray xanh de hien thi van toc hien tai cua player (nhan velocity voi 0.1f de thu hep tia ray va tranh bi qua dai)
    }

    public virtual void SetMoveInput(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    public virtual void SetJumpInput(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            jumpInput = true;
            jumpInputPressed = true;
            jumpBufferCounter = jumpBufferTime; // Reset jump buffer khi nhan phim nhay
        } else if (context.canceled)
        {
            jumpInput = false;
            jumpInputReleased = true;
        }
    }

    public virtual bool CanJump()
    {
        return (coyoteTimeCounter > 0) || (allowDoubleJump && hasDoubleJump);
    }

    public virtual MovementState GetMovementState()
    {
        return new MovementState
        {
            isGrounded = this.isGrounded,
            isJumping = velocity.y > 0.1f && !isGrounded,
            isFalling = velocity.y < -0.1f && !isGrounded,
            horizontalSpeed = Mathf.Abs(velocity.x),
            facingDirection = moveInput.x != 0 ? Mathf.Sign(moveInput.x) : 1f
        };
    }
}

[System.Serializable]
public class MovementState
{
    public bool isGrounded;
    public bool isJumping;
    public bool isFalling;
    public float horizontalSpeed;
    public float facingDirection;
}
