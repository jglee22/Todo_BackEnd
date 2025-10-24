# 🔧 기술 문서

## 📋 목차
1. [시스템 아키텍처](#시스템-아키텍처)
2. [데이터베이스 설계](#데이터베이스-설계)
3. [API 설계](#api-설계)
4. [보안 구현](#보안-구현)
5. [성능 최적화](#성능-최적화)
6. [배포 가이드](#배포-가이드)

## 🏗️ 시스템 아키텍처

### 전체 아키텍처
```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   React Client  │    │  ASP.NET Core   │    │   SQLite DB     │
│                 │    │     Web API     │    │                 │
│  - Components   │◄──►│  - Controllers  │◄──►│  - Tables       │
│  - Services     │    │  - Services     │    │  - Relations    │
│  - Types        │    │  - Models       │    │  - Indexes      │
└─────────────────┘    └─────────────────┘    └─────────────────┘
         │                       │
         │                       │
    ┌─────────┐              ┌─────────┐
    │ SignalR │              │  JWT    │
    │  Hub    │              │ Auth    │
    └─────────┘              └─────────┘
```

### 레이어드 아키텍처
```
┌─────────────────────────────────────────┐
│              Presentation Layer         │
│  ┌─────────────┐  ┌─────────────────┐  │
│  │ Controllers │  │   Middleware     │  │
│  └─────────────┘  └─────────────────┘  │
└─────────────────────────────────────────┘
┌─────────────────────────────────────────┐
│              Business Layer             │
│  ┌─────────────┐  ┌─────────────────┐  │
│  │  Services   │  │   Validators    │  │
│  └─────────────┘  └─────────────────┘  │
└─────────────────────────────────────────┘
┌─────────────────────────────────────────┐
│              Data Access Layer          │
│  ┌─────────────┐  ┌─────────────────┐  │
│  │ DbContext   │  │   Repositories  │  │
│  └─────────────┘  └─────────────────┘  │
└─────────────────────────────────────────┘
```

## 🗄️ 데이터베이스 설계

### ERD (Entity Relationship Diagram)
```
Users ──┐
        ├── Todos
        ├── WorkOrders (CreatedBy)
        ├── WorkOrders (AssignedTo)
        ├── Equipment (CreatedBy)
        ├── Equipment (AssignedTo)
        ├── MaintenanceRecords (CreatedBy)
        ├── MaintenanceRecords (AssignedTo)
        ├── EquipmentFailures (ReportedBy)
        ├── EquipmentFailures (AssignedTo)
        └── Notifications

WorkOrders ──┐
             ├── WorkOrderSteps
             ├── QualityChecks
             └── WorkOrderAttachments

Equipment ──┐
            ├── MaintenanceRecords
            ├── EquipmentFailures
            └── EquipmentAttachments
```

### 주요 테이블 구조

#### Users 테이블
```sql
CREATE TABLE Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE,
    Email TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    FirstName TEXT NOT NULL,
    LastName TEXT NOT NULL,
    Role INTEGER NOT NULL, -- 1: User, 2: Admin
    IsActive BOOLEAN NOT NULL DEFAULT 1,
    CreatedAt DATETIME NOT NULL,
    LastLoginAt DATETIME,
    UpdatedAt DATETIME
);
```

#### Todos 테이블
```sql
CREATE TABLE Todos (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    Description TEXT,
    Status INTEGER NOT NULL, -- 0: NotStarted, 1: InProgress, 2: Completed, 3: OnHold
    Category INTEGER NOT NULL, -- 0: Work, 1: Personal, 2: Study, 3: Other
    Priority INTEGER NOT NULL, -- 0: Low, 1: Medium, 2: High
    StartDate DATETIME,
    DueDate DATETIME,
    IsCompleted BOOLEAN NOT NULL DEFAULT 0,
    Tags TEXT,
    UserId INTEGER NOT NULL,
    CreatedAt DATETIME NOT NULL,
    UpdatedAt DATETIME NOT NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);
```

#### WorkOrders 테이블
```sql
CREATE TABLE WorkOrders (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderNumber TEXT NOT NULL UNIQUE,
    ProductName TEXT NOT NULL,
    Description TEXT,
    Status INTEGER NOT NULL, -- 0: Pending, 1: InProgress, 2: OnHold, 3: Completed
    Priority INTEGER NOT NULL, -- 0: Low, 1: Medium, 2: High, 3: Critical
    PlannedQuantity INTEGER NOT NULL,
    CompletedQuantity INTEGER DEFAULT 0,
    DefectiveQuantity INTEGER DEFAULT 0,
    StartDate DATETIME,
    DueDate DATETIME,
    CompletedDate DATETIME,
    AssignedToUserId INTEGER NOT NULL,
    CreatedByUserId INTEGER NOT NULL,
    CreatedAt DATETIME NOT NULL,
    UpdatedAt DATETIME NOT NULL,
    FOREIGN KEY (AssignedToUserId) REFERENCES Users(Id),
    FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id)
);
```

## 🔌 API 설계

### RESTful API 엔드포인트

#### 인증 API
```
POST /api/auth/login          # 로그인
POST /api/auth/register       # 회원가입
GET  /api/auth/me            # 현재 사용자 정보
GET  /api/auth/validate      # 토큰 유효성 검증
```

#### Todo API
```
GET    /api/todo             # Todo 목록 조회
GET    /api/todo/{id}        # 특정 Todo 조회
POST   /api/todo             # Todo 생성
PUT    /api/todo/{id}        # Todo 수정
DELETE /api/todo/{id}        # Todo 삭제
PATCH  /api/todo/{id}/complete # Todo 완료 토글
GET    /api/todo/stats       # Todo 통계
GET    /api/todo/dashboard   # 대시보드 데이터
```

#### MES API
```
GET    /api/workorder        # 작업지시서 목록
POST   /api/workorder        # 작업지시서 생성
PUT    /api/workorder/{id}   # 작업지시서 수정
DELETE /api/workorder/{id}   # 작업지시서 삭제
GET    /api/mesdashboard/*   # MES 대시보드 데이터
```

#### 설비 관리 API
```
GET    /api/equipment        # 설비 목록
POST   /api/equipment        # 설비 등록
PUT    /api/equipment/{id}   # 설비 수정
DELETE /api/equipment/{id}   # 설비 삭제
GET    /api/equipmentdashboard/* # 설비 대시보드 데이터
```

### API 응답 형식

#### 성공 응답
```json
{
  "success": true,
  "data": {
    // 실제 데이터
  },
  "message": "요청이 성공적으로 처리되었습니다."
}
```

#### 에러 응답
```json
{
  "success": false,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "입력 데이터가 유효하지 않습니다.",
    "details": [
      {
        "field": "title",
        "message": "제목은 필수입니다."
      }
    ]
  }
}
```

## 🔒 보안 구현

### JWT 인증
```csharp
// JWT 설정
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
```

### 비밀번호 해시
```csharp
// BCrypt를 사용한 비밀번호 해시
public static string HashPassword(string password)
{
    return BCrypt.Net.BCrypt.HashPassword(password);
}

public static bool VerifyPassword(string password, string hash)
{
    return BCrypt.Net.BCrypt.Verify(password, hash);
}
```

### CORS 설정
```csharp
services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("Content-Disposition");
    });
});
```

## ⚡ 성능 최적화

### 데이터베이스 최적화

#### 인덱스 설정
```sql
-- 자주 조회되는 컬럼에 인덱스 생성
CREATE INDEX IX_Todos_UserId ON Todos(UserId);
CREATE INDEX IX_Todos_Status ON Todos(Status);
CREATE INDEX IX_Todos_DueDate ON Todos(DueDate);
CREATE INDEX IX_WorkOrders_AssignedToUserId ON WorkOrders(AssignedToUserId);
CREATE INDEX IX_WorkOrders_Status ON WorkOrders(Status);
```

#### 쿼리 최적화
```csharp
// Include를 사용한 관련 데이터 로딩
var todos = await _context.Todos
    .Include(t => t.User)
    .Where(t => t.UserId == userId)
    .ToListAsync();

// 페이징 처리
var pagedTodos = await _context.Todos
    .Skip((page - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();
```

### 프론트엔드 최적화

#### 컴포넌트 최적화
```typescript
// React.memo를 사용한 리렌더링 방지
const TodoCard = React.memo(({ todo }: { todo: Todo }) => {
  return (
    <div className="todo-card">
      {/* 컴포넌트 내용 */}
    </div>
  );
});

// useMemo를 사용한 계산 최적화
const filteredTodos = useMemo(() => {
  return todos.filter(todo => 
    todo.status === selectedStatus
  );
}, [todos, selectedStatus]);
```

#### API 호출 최적화
```typescript
// Axios 인터셉터를 사용한 토큰 자동 추가
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});
```

## 🚀 배포 가이드

### Docker 설정

#### Dockerfile (Backend)
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["WebAPI/TodoAPI.csproj", "WebAPI/"]
RUN dotnet restore "WebAPI/TodoAPI.csproj"
COPY . .
WORKDIR "/src/WebAPI"
RUN dotnet build "TodoAPI.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "TodoAPI.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TodoAPI.dll"]
```

#### Dockerfile (Frontend)
```dockerfile
FROM node:18-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci --only=production
COPY . .
RUN npm run build

FROM nginx:alpine
COPY --from=build /app/build /usr/share/nginx/html
COPY nginx.conf /etc/nginx/nginx.conf
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
```

#### docker-compose.yml
```yaml
version: '3.8'
services:
  backend:
    build: ./WebAPI
    ports:
      - "5248:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Server=db;Database=TodoDB;User=sa;Password=YourPassword123!;
    depends_on:
      - db

  frontend:
    build: ./todo-frontend
    ports:
      - "3000:80"
    depends_on:
      - backend

  db:
    image: postgres:15
    environment:
      - POSTGRES_DB=TodoDB
      - POSTGRES_USER=sa
      - POSTGRES_PASSWORD=YourPassword123!
    volumes:
      - postgres_data:/var/lib/postgresql/data

volumes:
  postgres_data:
```

### 환경 변수 설정

#### appsettings.Production.json
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=TodoDB;User=sa;Password=YourPassword123!;"
  },
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "TodoAPI",
    "Audience": "TodoAPIUsers",
    "ExpiryMinutes": 60
  }
}
```

## 📊 모니터링 및 로깅

### 로깅 설정
```csharp
// Program.cs
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.AddEventSourceLogger();

// 컨트롤러에서 로깅 사용
public class TodoController : ControllerBase
{
    private readonly ILogger<TodoController> _logger;

    public TodoController(ILogger<TodoController> logger)
    {
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult> GetTodos()
    {
        _logger.LogInformation("Todo 목록 조회 요청");
        // 로직 구현
    }
}
```

### 성능 모니터링
```csharp
// 성능 측정을 위한 미들웨어
public class PerformanceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceMiddleware> _logger;

    public PerformanceMiddleware(RequestDelegate next, ILogger<PerformanceMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        
        await _next(context);
        
        stopwatch.Stop();
        _logger.LogInformation("Request {Method} {Path} took {ElapsedMilliseconds}ms",
            context.Request.Method, context.Request.Path, stopwatch.ElapsedMilliseconds);
    }
}
```

## 🧪 테스트 전략

### 단위 테스트
```csharp
[Test]
public async Task CreateTodo_ValidData_ReturnsCreatedTodo()
{
    // Arrange
    var todoDto = new TodoDto
    {
        Title = "Test Todo",
        Description = "Test Description",
        Status = TodoStatus.NotStarted,
        Category = TodoCategory.Work,
        Priority = TodoPriority.Medium
    };

    // Act
    var result = await _todoService.CreateTodoAsync(todoDto, 1);

    // Assert
    Assert.IsNotNull(result);
    Assert.AreEqual("Test Todo", result.Title);
}
```

### 통합 테스트
```csharp
[Test]
public async Task GetTodos_ReturnsPagedResult()
{
    // Arrange
    var client = _factory.CreateClient();
    client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", _token);

    // Act
    var response = await client.GetAsync("/api/todo");

    // Assert
    response.EnsureSuccessStatusCode();
    var content = await response.Content.ReadAsStringAsync();
    var result = JsonSerializer.Deserialize<PagedResult<Todo>>(content);
    Assert.IsNotNull(result);
}
```

---

이 기술 문서는 프로젝트의 기술적 세부사항을 상세히 설명합니다. 면접에서 기술적 질문이 나올 때 참고하시면 됩니다.
