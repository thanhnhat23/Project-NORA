using UnityEngine;

[CreateAssetMenu(menuName = "Player Data")]
public class PlayerData : ScriptableObject
{
    [HideInInspector] public float slideGravity; // Hệ số trọng lực khi trượt trên tường
    [HideInInspector] public float gravityStrength; // Độ mạnh của trọng lực được tính toán từ jumpHeight và jumpTimeToApex
    [HideInInspector] public float gravityScale; // Hệ số trọng lực được tính toán từ gravityStrength và giá trị trọng lực mặc định của Unity

    [Space(5)]
    public float fallGravityMultiplier = 1.5f; // Độ mạnh của trọng lực khi rơi tự do
    public float maxFallSpeed = 30f; // Độ nhanh tối đa khi rơi tự do (Lúc không nhấn xuống)
    [Space(5)]
    public float fastFallGravityMultiplier = 2.5f; // Độ mạnh của trọng lực khi rơi nhanh (nhấn xuống)
    public float maxFastFallSpeed = 60f; // Độ nhanh tối đa khi rơi nhanh (Lúc nhấn xuống)

    [Space(20)]
    [Header("Run")]
    public float runMaxSpeed = 8.5f; // Tốc độ tối đa khi chạy
    public float runAcceleration = 8f; // Độ nhanh tăng tốc khi bắt đầu chạy
    [HideInInspector] public float runAccelAmount; // Giá trị tăng tốc thực tế được tính toán từ runAcceleration và runMaxSpeed
    public float runDecceleration = 8f; // Độ nhanh giảm tốc khi dừng chạy hoặc thay đổi hướng
    [HideInInspector] public float runDeccelAmount; // Giá trị giảm tốc thực tế được tính toán từ runDecceleration và runMaxSpeed
    [Space(5)]
    [Range(0f, 1f)] public float accelerationInAir = 0.5f; // Tỷ lệ tăng tốc khi ở trên không (0 = không tăng tốc, 1 = tăng tốc bình thường)
    [Range(0f, 1f)] public float deccelerationInAir = 0.5f; // Tỷ lệ giảm tốc khi ở trên không (0 = không giảm tốc, 1 = giảm tốc bình thường)
    [Space(5)]
    public bool doConserveMomentum = true; // Nếu true, khi thay đổi hướng trong không khí, sẽ giữ lại một phần động lượng ban đầu để tạo cảm giác mượt mà hơn

    [Space(20)]
    [Header("Jump")]
    [Range(0, 2)] public int extraJumps = 1; // Số lần nhảy phụ tối đa (double jump = 1, triple jump = 2)
    public float jumpHeight = 4f; // Chiều cao tối đa của cú nhảy
    public float jumpTimeToApex = 0.4f; // Thời gian để đạt đến đỉnh của cú nhảy (từ lúc bắt đầu nhảy đến khi đạt độ cao tối đa)
    [HideInInspector] public float jumpForce; // Lực nhảy thực tế được tính toán từ jumpHeight và jumpTimeToApex

    [Header("Both Jumps")]
    public float jumpCutGravityMultiplier = 2f; // Độ mạnh của trọng lực khi cắt ngắn cú nhảy
    [Range(0f, 1f)] public float jumpHangGravityMultiplier = 0.5f; // Độ mạnh của trọng lực khi ở trạng thái "nhảy lơ lửng"
    public float jumpHangTimeThreshold = 0.1f; // Thời gian tối thiểu sau khi bắt đầu nhảy để áp dụng hiệu ứng "nhảy lơ lửng"
    [Space(0.5f)]
    public float jumpHangAccelerationMultiplier = 1.2f; // Hệ số tăng tốc khi ở trạng thái "nhảy lơ lửng"
    public float jumpHangMaxSpeedMultiplier = 1.2f; // Hệ số tốc độ tối đa khi ở trạng thái "nhảy lơ lửng"

    [Header("Wall Jump")]
    public bool doTurnOnWallJump = false; 
    public Vector2 wallJumpForce = new Vector2(12f, 16f); // Lực nhảy khi thực hiện wall jump (x = lực ngang, y = lực dọc)
    [Space(5)]
    [Range(0f, 1f)] public float wallJumpRunLerp = 0.6f; // Hệ số lerp để điều chỉnh tốc độ chạy sau khi wall jump (0 = không thay đổi tốc độ, 1 = áp dụng hoàn toàn lực wall jump)
    [Range(0f, 1.5f)] public float wallJumpTime = 0.2f; // Thời gian tối đa sau khi thực hiện wall jump mà người chơi vẫn có thể điều khiển nhân vật theo hướng của lực wall jump

    [Space(20)]
    public float slideSpeed = 6f; // Tốc độ trượt trên tường
    public float slideAcceleration = 4f; // Độ nhanh tăng tốc khi bắt đầu trượt trên tường

    [Header("Assists")]
    [Range(0.01f, 0.5f)] public float coyoteTime = 0.2f; // Thời gian tối đa sau khi rời khỏi mặt đất mà người chơi vẫn có thể nhảy (coyote time)
    [Range(0.01f, 0.5f)] public float jumpBufferTime = 0.2f; // Thời gian tối đa sau khi nhấn nút nhảy mà người chơi vẫn có thể thực hiện cú nhảy

    [Space(20)]
    [Header("Dash")]
    public bool doTurnOnDash = false;
    public int dashAmount = 1; // Số lần dash tối đa trước khi cần chạm đất để reset
    public float dashSpeed = 20f; // Tốc độ của dash
    public float dashSleepTime = 0.05f; // Thời gian "ngủ" sau khi bắt đầu dash, trong thời gian này người chơi không thể điều khiển nhân vật để tạo cảm giác dash mạnh mẽ hơn
    [Space(5)]
    public float dashAttackTime = 0.15f; // Thời gian sau khi bắt đầu dash mà người chơi có thể tấn công
    [Space(5)]
    public float dashEndTime = 0.1f; // Thời gian sau khi kết thúc dash mà người chơi vẫn giữ được tốc độ dash trước khi trở về trạng thái bình thường
    public Vector2 dashEndSpeed = new Vector2(8f, 0f); // Tốc độ được giữ lại sau khi kết thúc dash (x = tốc độ ngang, y = tốc độ dọc)
    [Range(0f, 1f)] public float dashEndRunLerp = 0.5f; // Hệ số lerp để điều chỉnh tốc độ chạy sau khi kết thúc dash (0 = không thay đổi tốc độ, 1 = áp dụng hoàn toàn tốc độ dashEndSpeed)
    [Space(5)]
    public float dashRefillTime = 0.5f; // Thời gian cần thiết để hồi lại một lần dash sau khi đã sử dụng hết dashAmount, nếu người chơi không chạm đất trong thời gian này, dash sẽ tự động hồi lại để tránh tình trạng người chơi bị mắc kẹt trong không trung mà không thể dash
    [Space(5)]
    [Range(0.01f, 0.5f)] public float dashBufferTime = 0.15f; // Thời gian tối đa sau khi nhấn nút dash mà người chơi vẫn có thể thực hiện cú dash

    // [Header("Wall Climbing")]
    // public bool doTurnOnWallClimb = false;
    // public float wallClimbSpeed = 5f;

    [Header("Drop Down")]
    public float dropDownDuration = 0.25f;

    private void OnValidate()
    {
        // g = -(2 * h) / t^2
        gravityStrength = -(2 * jumpHeight) / (jumpTimeToApex * jumpTimeToApex);
        gravityScale = gravityStrength / Physics2D.gravity.y;

        runAccelAmount = (50 * runAcceleration) / runMaxSpeed;
        runDeccelAmount = (50 * runDecceleration) / runMaxSpeed;

        jumpForce = Mathf.Abs(gravityStrength) * jumpTimeToApex;

        runAcceleration = Mathf.Clamp(runAcceleration, 0.01f, runMaxSpeed);
        runDecceleration = Mathf.Clamp(runDecceleration, 0.01f, runMaxSpeed);

        slideGravity = gravityScale * 0.9f;
    }
}
