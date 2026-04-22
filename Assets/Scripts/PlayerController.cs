using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public PlayerData Data;
    private Rigidbody2D rb;
    private Animator anm;
    private BoxCollider2D bc;

    #region State Parameters
    public bool isFacingRight { get; private set;  }
    public bool isJumping { get; private set; }
    public bool isWallJumping { get; private set; }
    public bool isDashing { get; private set; }
    public bool isSliding { get; private set; }
    public bool isWallClimbing { get; private set; }
    public bool isOnPlatform { get; private set; }
    public bool isGrounded { get { return LastOnGroundTime > 0; } }

    // Timers
    public float LastOnGroundTime { get; private set; }
    public float LastOnWallTime { get; private set; }
    public float LastOnWallRightTime { get; private set; }
    public float LastOnWallLeftTime { get; private set; }

    // Jump
    private int _extraJumpsLeft;
    private bool _isJumpCut;
    private bool _isJumpFalling;

    // Wall Jump
    private float _wallJumpStartTime;
    private int _lastWallJumpDirection;

    // Dash
    private int _dashesLeft;
    private bool _dashRefilling;
    private Vector2 _lastDashDirection;
    private bool _isDashAttacking;
    private int _platformContacts;
    #endregion

    #region Input Parameters
    private Vector2 _moveInput;

    public float LastPressedJumpTime { get; private set; }
    public float LastPressedDashTime { get; private set; }
    #endregion

    #region Check Parameters
    [Header("Checks")]
    [SerializeField] Transform _groundCheck;
    [SerializeField] Vector2 _groundCheckSize = new Vector2(1f, 0.5f);
    [SerializeField] Transform _frontWallCheckPoint;
    [SerializeField] Transform _backWallCheckPoint;
    [SerializeField] Vector2 _wallCheckSize = new Vector2(0.5f, 1f);
    #endregion

    #region Layer & Tag Parameters
    [Header("Layers & Tags")]
    [SerializeField] LayerMask _groundLayer = 1 << 6;
    #endregion

    private void Awake()
    {
        InitializeComponents();
        ConfigureRigidbody();
    }

    protected virtual void InitializeComponents()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (anm == null) anm = GetComponent<Animator>();
        if (bc == null) bc = GetComponent<BoxCollider2D>();
    }

    protected virtual void ConfigureRigidbody()
    {
        rb.freezeRotation = true; // Khoa xoay cua Rigidbody2D de tranh bi xoay khi di chuyen
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // Chon che do phat hien va cham lien tuc de tranh bi xuyen vat khi di chuyen nhanh
        rb.interpolation = RigidbodyInterpolation2D.Interpolate; // Chon che do noi suy de di chuyen mem mai hon
        rb.gravityScale = 0;
    }

    private void Start()
    {
        SetGravityScale(Data.gravityScale);
        isFacingRight = true;
        _extraJumpsLeft = Mathf.Max(0, Data.extraJumps);
        _platformContacts = 0;
        isOnPlatform = false;
    }

    private void Update()
    {
        LastOnGroundTime -= Time.deltaTime;
        LastOnWallTime -= Time.deltaTime;
        LastOnWallRightTime -= Time.deltaTime;
        LastOnWallLeftTime -= Time.deltaTime;

        LastPressedDashTime -= Time.deltaTime;
        LastPressedJumpTime -= Time.deltaTime;

        if (_moveInput.x != 0)
        {
            CheckDirectionToFace(_moveInput.x > 0);
        }

        #region Collision Checks
        if (!isDashing && !isJumping)
        {
            // Kiểm tra nếu nhân vật đang chạm đất
            if (Physics2D.OverlapBox(_groundCheck.position, _groundCheckSize, 0, _groundLayer))
            {
                LastOnGroundTime = Data.coyoteTime;
            }

            // Kiểm tra nếu nhân vật đang chạm tường bên phải
            if (((Physics2D.OverlapBox(_frontWallCheckPoint.position, _wallCheckSize, 0, _groundLayer) && isFacingRight) || 
                (Physics2D.OverlapBox(_backWallCheckPoint.position, _wallCheckSize, 0, _groundLayer) && !isFacingRight)) && !isWallJumping)
                LastOnWallRightTime = Data.coyoteTime;

            // Kiểm tra nếu nhân vật đang chạm tường bên trái
            if (((Physics2D.OverlapBox(_frontWallCheckPoint.position, _wallCheckSize, 0, _groundLayer) && !isFacingRight) || 
                (Physics2D.OverlapBox(_backWallCheckPoint.position, _wallCheckSize, 0, _groundLayer) && isFacingRight)) && !isWallJumping)
                LastOnWallLeftTime = Data.coyoteTime;

            // Cập nhật thời gian chạm tường cuối cùng
            LastOnWallTime = Mathf.Max(LastOnWallRightTime, LastOnWallLeftTime);
        } 
        #endregion

        #region Jump Checks
        if (isJumping && rb.linearVelocity.y < 0)
        {
            isJumping = false;
            _isJumpFalling = true;
        }

        if (isWallJumping && Time.time - _wallJumpStartTime > Data.wallJumpTime)
        {
            isWallJumping = false;
        }

        if (LastOnGroundTime > 0 && !isJumping && !isWallJumping)
        {
            _isJumpCut = false;
            _isJumpFalling = false;
            _extraJumpsLeft = Mathf.Max(0, Data.extraJumps);
        }

        if (!isDashing)
        {
            // Jump
            if (CanJump() && LastPressedJumpTime > 0)
            {
                isJumping = true;
                isWallJumping = false;
                _isJumpCut = false;
                _isJumpFalling = false;
                Jump();
            }

            // Wall Jump
            else if (CanWallJump() && LastPressedJumpTime > 0)
            {
                isWallJumping = true;
                isJumping = false;
                _isJumpCut = false;
                _isJumpFalling = false;

                _wallJumpStartTime = Time.time;
                _lastWallJumpDirection = (LastOnWallRightTime > 0) ? -1 : 1; // Nếu chạm tường bên phải thì nhảy về bên trái, ngược lại thì nhảy về bên phải

                WallJump(_lastWallJumpDirection);
            }
            
            // Extra Jump
            else if (CanExtraJump() && LastPressedJumpTime > 0)
            {
                isJumping = true;
                isWallJumping = false;
                _isJumpCut = false;
                _isJumpFalling = false;
                _extraJumpsLeft--;
                
                Jump();
            }
        }
        #endregion

        #region Dash Checks
        if (CanDash() && LastPressedDashTime > 0)
        {
            Sleep(Data.dashSleepTime);

            if (_moveInput != Vector2.zero) _lastDashDirection = _moveInput;
            else _lastDashDirection = isFacingRight ? Vector2.right : Vector2.left;

            isDashing = true;
            isJumping = false;
            isWallJumping = false;
            _isJumpCut = false;

            StartCoroutine(nameof(StartDash), _lastDashDirection);
        }
        #endregion

        #region Side Checks
        if (CanSlide() && ((LastOnWallLeftTime > 0 && _moveInput.x < 0) || (LastOnWallRightTime > 0 && _moveInput.x > 0)))
        {
            isSliding = true;
        }
        else
        {
            isSliding = false;
        }
        #endregion

        #region Gravity
        if (!_isDashAttacking) {
            if (isSliding) {
                SetGravityScale(Data.slideGravity);
            }
            else if (rb.linearVelocity.y < 0 && _moveInput.y < 0)
            {
                SetGravityScale(Data.gravityScale * Data.fastFallGravityMultiplier);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -Data.maxFastFallSpeed));
            }
            else if (_isJumpCut)
            {
                SetGravityScale(Data.gravityScale * Data.jumpCutGravityMultiplier);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -Data.maxFallSpeed));
            }
            else if ((isJumping || isWallJumping || _isJumpFalling) && Mathf.Abs(rb.linearVelocity.y) < Data.jumpHangTimeThreshold)
            {
                SetGravityScale(Data.gravityScale * Data.jumpHangGravityMultiplier);
            }
            else if (rb.linearVelocity.y < 0)
            {
                SetGravityScale(Data.gravityScale * Data.fallGravityMultiplier);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -Data.maxFallSpeed));
            }
            else
            {
                SetGravityScale(Data.gravityScale);
            }
        }
        else SetGravityScale(0);
        #endregion
    }

    #region FixedUpdate
    private void FixedUpdate()
    {
        // Handle Run
        if (!isDashing)
        {
            if (isWallJumping) Run(Data.wallJumpRunLerp);
            else Run(1);
        } else if (_isDashAttacking)
        {
            Run(Data.dashEndRunLerp);
        }

        if (isSliding) Slide();

        if (_moveInput.x > 0.01f)
            transform.localScale = new Vector3(5, 5, 1);
        else if (_moveInput.x < -0.01f)
            transform.localScale = new Vector3 (-5, 5, 1);

        anm.SetFloat("xVelocity", Mathf.Abs(rb.linearVelocity.x));
        anm.SetFloat("yVelocity", rb.linearVelocity.y);

        anm.SetBool("isJump", rb.linearVelocity.y > 0.1f && LastOnGroundTime <= 0);
    }
    #endregion

    #region Input Callbacks
    public void OnMove(InputAction.CallbackContext context)
    {
        _moveInput = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            LastPressedJumpTime = Data.jumpBufferTime;
        }

        if (context.canceled)   
        {
            if (CanJumpCut() || CanWallJumpCut())
            {
                _isJumpCut = true;
            }
        }
    }

    public void OnDash(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            LastPressedDashTime = Data.dashBufferTime;
        }
    }

    public void OnDropDown(InputAction.CallbackContext context)
    {
        if (context.performed && CanDropDown())
        {
            StartCoroutine(DisablePlayerCollision(Data.dropDownDuration));
        }
    }
    #endregion

    #region General Methods
    public void SetGravityScale(float scale)
    {
        rb.gravityScale = scale;
    }

    private void Sleep(float duration)
    {
        StartCoroutine(nameof(PerformSleep), duration);
    }

    private IEnumerator PerformSleep(float duration)
    {
        Time.timeScale = 0;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = 1;
    }
    #endregion

    #region Run Methods
    private void Run(float lerpAmount)
    {
        float targetSpeed = _moveInput.x * Data.runMaxSpeed;
        targetSpeed = Mathf.Lerp(rb.linearVelocity.x, targetSpeed, lerpAmount);

        #region Calculate Acceleration
        float accelerationRate;
        if (LastOnGroundTime > 0) accelerationRate = (Mathf.Abs(targetSpeed) > 0.01f) ? Data.runAcceleration : Data.runDecceleration;
        else accelerationRate = (Mathf.Abs(targetSpeed) > 0.01f) ? Data.runAcceleration * Data.accelerationInAir : Data.runDecceleration * Data.deccelerationInAir;
        #endregion

        #region Add Bonus Jump Apex Acceleration
        if ((isJumping || isWallJumping || _isJumpFalling) && Mathf.Abs(rb.linearVelocity.y) < Data.jumpHangTimeThreshold)
        {
            accelerationRate *= Data.jumpHangAccelerationMultiplier;
            targetSpeed *= Data.jumpHangMaxSpeedMultiplier;
        }
        #endregion

        #region Conserve Momentum
        if (Data.doConserveMomentum && Mathf.Abs(rb.linearVelocity.x) > Mathf.Abs(targetSpeed) && Mathf.Sign(rb.linearVelocity.x) == Mathf.Sign(targetSpeed) && Mathf.Abs(targetSpeed) > 0.01f && LastOnGroundTime < 0)
        {
            accelerationRate = 0;
        }
        #endregion

        float speedDif = targetSpeed - rb.linearVelocity.x;
        float movement = speedDif * accelerationRate;
        rb.AddForce(movement * Vector2.right, ForceMode2D.Force);
    }

    private void Turn()
    {
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
        isFacingRight = !isFacingRight;
    }
    #endregion

    #region Jump Methods
    private void Jump()
    {
        LastPressedJumpTime = 0;
        LastOnGroundTime = 0;

        #region Perform Jump
        float force = Data.jumpForce;
        if  (rb.linearVelocity.y < 0) force -= rb.linearVelocity.y;
        rb.AddForce(Vector2.up * force, ForceMode2D.Impulse);
        #endregion
    }

    private void WallJump(int dir)
    {
        LastPressedJumpTime = 0;
        LastOnWallTime = 0;
        LastOnWallRightTime = 0;
        LastOnWallLeftTime = 0;

        #region Perform Wall Jump
        Vector2 force = new Vector2(Data.wallJumpForce.x, Data.wallJumpForce.y);
        force.x *= dir;

        if (Mathf.Sign(rb.linearVelocity.x) != Mathf.Sign(force.x)) force.x -= rb.linearVelocity.x;
        if (rb.linearVelocity.y < 0) force.y -= rb.linearVelocity.y;

        rb.AddForce(force, ForceMode2D.Impulse);
        #endregion
    }
    #endregion

    #region Dash Methods
    private IEnumerator StartDash(Vector2 dir)
    {
        LastOnGroundTime = 0;
        LastPressedDashTime = 0;

        float startTime = Time.time;

        _dashesLeft--;
        _isDashAttacking = true;

        SetGravityScale(0);

        while (Time.time - startTime <= Data.dashAttackTime)
        {
            rb.linearVelocity = dir.normalized * Data.dashSpeed;
            yield return null;
        }

        startTime = Time.time;
        _isDashAttacking = false;

        SetGravityScale(Data.gravityScale);
        rb.linearVelocity = Data.dashEndSpeed * dir.normalized;

        while (Time.time - startTime <= Data.dashEndTime)
        {
            yield return null;
        }

        isDashing = false;
    }

    private IEnumerator RefillDash(int amount)
    {
        _dashRefilling = true;
        yield return new WaitForSeconds(Data.dashRefillTime);
        _dashRefilling = false;
        _dashesLeft = Mathf.Min(Data.dashAmount, _dashesLeft + 1);
    }
    #endregion

    #region Drop Down Methods
    private IEnumerator DisablePlayerCollision(float duration)
    {
        float previousCoyoteTime = Data.coyoteTime;
        bc.enabled = false;
        Data.coyoteTime = 0;
        yield return new WaitForSeconds(duration);
        bc.enabled = true;
        Data.coyoteTime = previousCoyoteTime;
    }
    
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Platform"))
        {
            _platformContacts++;
            isOnPlatform = _platformContacts > 0;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Platform"))
        {
            if (_platformContacts == 0)
            {
                _platformContacts = 1;
            }

            isOnPlatform = true;
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Platform"))
        {
            _platformContacts = Mathf.Max(0, _platformContacts - 1);
            isOnPlatform = _platformContacts > 0;
        }
    }
    #endregion
    
    #region Other Movements Methods
    private void Slide()
    {
        if (rb.linearVelocity.y > 0) 
            rb.AddForce(-rb.linearVelocity.y * Vector2.up, ForceMode2D.Impulse);

        float speedDif = Data.slideSpeed - rb.linearVelocity.y;
        float movement = speedDif * Data.slideAcceleration;

        movement = Mathf.Clamp(movement, -Mathf.Abs(speedDif) * (1 / Time.fixedDeltaTime), Mathf.Abs(speedDif) * (1 / Time.fixedDeltaTime));
        rb.AddForce(movement * Vector2.up);
    }
    #endregion

    #region Check Methods
    public void CheckDirectionToFace(bool isMovingRight)
    {
        if (isMovingRight != isFacingRight)
        {
            Turn();
        }
    }

    public bool CanJump()
    {
        return LastOnGroundTime > 0 && !isJumping && bc.enabled;
    }

    public bool CanWallJump()
    {
        if (Data.doTurnOnWallJump)
        {
            return LastPressedJumpTime > 0 && LastOnWallTime > 0 && LastOnGroundTime <= 0 && (!isWallJumping ||
			       (LastOnWallRightTime > 0 && _lastWallJumpDirection == 1) || (LastOnWallLeftTime > 0 && _lastWallJumpDirection == -1));
        } else return false;
    }

    public bool CanExtraJump()
    {
        return _extraJumpsLeft > 0 && LastOnGroundTime <= 0 && LastOnWallTime <= 0 && !isWallJumping && bc.enabled;
    }

    private bool CanJumpCut()
    {
        return isJumping && rb.linearVelocity.y > 0;
    }

    private bool CanWallJumpCut()
    {
        return isWallJumping && rb.linearVelocity.y > 0;
    }

    private bool CanDash()
    {
        if (Data.doTurnOnDash)
        {
            if (!isDashing && _dashesLeft < Data.dashAmount && LastOnGroundTime > 0 && !_dashRefilling)
            {
                StartCoroutine(nameof(RefillDash), 1);
            }

            return _dashesLeft > 0;
        } else return false;
    }

    private bool CanSlide()
    {
        return LastOnWallTime > 0 && !isJumping && !isDashing && LastOnGroundTime < 0;
    }

    private bool CanDropDown()
    {
        return isGrounded && isOnPlatform && bc.enabled;
    }
    #endregion

    #region  Editor methods
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(_groundCheck.position, _groundCheckSize);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireCube(_frontWallCheckPoint.position, _wallCheckSize);
        Gizmos.DrawWireCube(_backWallCheckPoint.position, _wallCheckSize);
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, isFacingRight ? Vector2.right : Vector2.left);
    }
    #endregion
}