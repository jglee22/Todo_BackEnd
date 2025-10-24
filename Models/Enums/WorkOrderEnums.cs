namespace TodoAPI.Models.Enums
{
    public enum WorkOrderStatus
    {
        Pending = 0,        // 대기
        InProgress = 1,     // 진행중
        OnHold = 2,         // 보류
        Completed = 3,      // 완료
        Cancelled = 4       // 취소
    }

    public enum WorkOrderPriority
    {
        Low = 0,           // 낮음
        Medium = 1,        // 보통
        High = 2,          // 높음
        Critical = 3       // 긴급
    }

    public enum WorkOrderStepStatus
    {
        Pending = 0,        // 대기
        InProgress = 1,     // 진행중
        Completed = 2,      // 완료
        Skipped = 3         // 건너뜀
    }

    public enum QualityCheckType
    {
        Inspection = 0,     // 검사
        Test = 1,          // 시험
        Measurement = 2,   // 측정
        Verification = 3   // 검증
    }

    public enum QualityCheckResult
    {
        Pending = 0,       // 대기
        Passed = 1,        // 합격
        Failed = 2,        // 불합격
        Conditional = 3    // 조건부 합격
    }

    // 설비 관리 관련 열거형
    public enum EquipmentType
    {
        Machine = 0,        // 기계
        Tool = 1,          // 공구
        Vehicle = 2,       // 차량
        Computer = 3,      // 컴퓨터
        Instrument = 4,    // 계측기
        Other = 5         // 기타
    }

    public enum EquipmentStatus
    {
        Operational = 0,   // 가동중
        Idle = 1,          // 대기중
        Maintenance = 2,    // 정비중
        Breakdown = 3,     // 고장
        Retired = 4        // 폐기
    }

    public enum MaintenanceType
    {
        Preventive = 0,    // 예방정비
        Corrective = 1,    // 수리정비
        Predictive = 2,    // 예측정비
        Emergency = 3      // 긴급정비
    }

    public enum MaintenanceStatus
    {
        Scheduled = 0,     // 예정
        InProgress = 1,    // 진행중
        Completed = 2,     // 완료
        Cancelled = 3,     // 취소
        Overdue = 4       // 지연
    }

    public enum FailureType
    {
        Mechanical = 0,    // 기계적 고장
        Electrical = 1,   // 전기적 고장
        Hydraulic = 2,    // 유압 고장
        Pneumatic = 3,    // 공압 고장
        Software = 4,     // 소프트웨어 고장
        Human = 5,        // 인적 오류
        Environmental = 6, // 환경적 요인
        Other = 7         // 기타
    }

    public enum FailureSeverity
    {
        Low = 0,          // 낮음
        Medium = 1,       // 보통
        High = 2,         // 높음
        Critical = 3      // 심각
    }
}
