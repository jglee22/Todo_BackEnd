# 🏭 MES (제조실행시스템) 포트폴리오 프로젝트

## 📖 프로젝트 개요

본 프로젝트는 MES(Manufacturing Execution System) 수준의 통합 관리 시스템으로, Todo 관리부터 작업지시서, 설비관리까지 제조업체에서 실제 사용되는 기능들을 구현한 풀스택 웹 애플리케이션입니다.

## 🎯 주요 기능

### 📋 Todo 관리 시스템
- CRUD 작업: 생성, 조회, 수정, 삭제
- 상태 관리: 완료, 진행중, 시작전, 보류
- 우선순위: 높음, 보통, 낮음
- 카테고리: 업무, 개인, 학습, 기타
- 하위 작업: 세부 단계별 작업 관리
- 자동 완료: 모든 하위 작업 완료 시 메인 작업 자동 완료

### 🏭 MES (제조실행시스템)
- 작업지시서 관리: 생산 주문 생성 및 추적
- 단계별 진행: 작업 단계별 상태 관리
- 품질관리: 품질 검사 항목 및 결과 관리
- 파일 첨부: 작업 관련 문서 및 이미지 첨부
- 실시간 알림: 작업 상태 변경 시 알림

### 🔧 설비 관리 시스템
- 설비 등록: 설비 정보 및 상태 관리
- 정비 기록: 예방정비, 수리정비 기록
- 고장 관리: 고장 신고 및 해결 과정 추적
- 정비 일정: 정비 스케줄링 및 알림

### 📊 대시보드 및 통계
- 실시간 대시보드: 각 모듈별 현황 대시보드
- 차트 시각화: 파이차트, 바차트, 라인차트
- 필터링: 상태, 우선순위, 카테고리별 필터
- 통계 분석: 완료율, 진행률, 지연율 분석

### 🔔 알림 시스템
- 실시간 알림: SignalR 기반 실시간 알림
- 마감일 알림: 마감일 임박 시 자동 알림
- 백그라운드 서비스: 스케줄된 알림 처리

### 📁 파일 관리
- 파일 업로드: 다양한 형식 지원 (PDF, TXT, ZIP 등)
- 파일 다운로드: 원본 파일명 유지
- Excel 내보내기: 데이터를 Excel 형식으로 내보내기

## 🛠️ 기술 스택

### Frontend
- React 18 - 사용자 인터페이스
- TypeScript - 타입 안전성
- Recharts - 차트 라이브러리
- Axios - HTTP 클라이언트
- React Router - 라우팅
- SignalR Client - 실시간 통신

### Backend
- ASP.NET Core 8 - 웹 API
- Entity Framework Core - ORM
- SQLite - 데이터베이스
- JWT - 인증
- BCrypt - 비밀번호 해시
- SignalR - 실시간 통신
- EPPlus - Excel 처리

### 개발 도구
- Visual Studio Code - IDE
- Git - 버전 관리
- PowerShell - 터미널

## 🚀 설치 및 실행

### 1. 저장소 클론
```bash
git clone [repository-url]
cd WebAPI
```

### 2. 백엔드 실행
```bash
# 백엔드 디렉토리로 이동
cd WebAPI

# 의존성 복원
dotnet restore

# 데이터베이스 마이그레이션
dotnet ef database update

# 애플리케이션 실행
dotnet run
```

### 3. 프론트엔드 실행
```bash
# 프론트엔드 디렉토리로 이동
cd ../todo-frontend

# 의존성 설치
npm install

# 개발 서버 실행
npm start
```

### 4. 접속
- 프론트엔드: http://localhost:3000
- 백엔드 API: http://localhost:5248

## 👤 로그인 정보

### 관리자 계정
- 사용자명: `admin`
- 비밀번호: `admin123`

### 일반 사용자 계정
- 사용자명: `kim.manager` / 비밀번호: `password123`
- 사용자명: `lee.operator` / 비밀번호: `password123`
- 사용자명: `park.engineer` / 비밀번호: `password123`
- 사용자명: `choi.technician` / 비밀번호: `password123`

## 📁 프로젝트 구조

```
WebAPI/
├── Controllers/          # API 컨트롤러
├── Models/              # 데이터 모델
├── Services/            # 비즈니스 로직
├── Data/                # 데이터베이스 컨텍스트
├── Middleware/          # 미들웨어
├── Migrations/          # 데이터베이스 마이그레이션
└── Program.cs           # 애플리케이션 진입점

todo-frontend/
├── src/
│   ├── components/      # React 컴포넌트
│   ├── services/        # API 서비스
│   ├── types/           # TypeScript 타입 정의
│   ├── utils/           # 유틸리티 함수
│   └── App.tsx          # 메인 애플리케이션
└── package.json         # 의존성 관리
```

## 🎨 주요 화면

### 1. 로그인 화면
- JWT 기반 인증
- 사용자 역할별 접근 권한

### 2. Todo 대시보드
- 통계 카드 (전체, 완료, 진행중, 지연)
- 상태별 파이차트
- 우선순위별 바차트
- 최근 작업 목록

### 3. MES 대시보드
- 작업지시서 현황
- 품질관리 통계
- 사용자별 성과 분석
- 지연 작업 알림

### 4. 설비 관리 대시보드
- 설비 상태 현황
- 정비 일정 관리
- 고장률 분석
- 부서별 설비 활용률

## 🔧 핵심 구현 사항

### 1. 아키텍처 설계
- **레이어드 아키텍처**: Controller → Service → Repository
- **의존성 주입**: DI Container 활용
- **미들웨어 패턴**: 예외 처리, 인증, 로깅

### 2. 데이터베이스 설계
- **정규화된 테이블 구조**
- **외래키 관계 설정**
- **마이그레이션 관리**
- **시드 데이터 자동 생성**

### 3. 보안 구현
- **JWT 토큰 기반 인증**
- **BCrypt 비밀번호 해시**
- **권한 기반 접근 제어**
- **CORS 정책 설정**

### 4. 실시간 통신
- **SignalR Hub 구현**
- **연결 상태 관리**
- **그룹 기반 알림**

## 📈 성능 최적화

### 1. 데이터베이스
- **인덱스 최적화**
- **쿼리 성능 튜닝**
- **페이징 처리**

### 2. 프론트엔드
- **컴포넌트 최적화**
- **메모이제이션**
- **지연 로딩**

### 3. API
- **비동기 처리**
- **캐싱 전략**
- **응답 압축**

## 🧪 테스트

### 1. 단위 테스트
- 서비스 레이어 테스트
- 유틸리티 함수 테스트

### 2. 통합 테스트
- API 엔드포인트 테스트
- 데이터베이스 연동 테스트

### 3. 사용자 테스트
- 실제 사용자 시나리오 테스트
- 성능 테스트

## 🚀 배포

### 1. 개발 환경
- 로컬 개발 서버
- SQLite 데이터베이스

### 2. 프로덕션 환경
- Docker 컨테이너화
- PostgreSQL 데이터베이스
- Nginx 리버스 프록시

## 📝 개발 일지

### Week 1: 기본 Todo 시스템
- React + TypeScript 프로젝트 설정
- 기본 CRUD 기능 구현
- 상태 관리 및 필터링

### Week 2: 고급 기능 추가
- 하위 작업 시스템
- 파일 첨부 기능
- 캘린더 뷰

### Week 3: MES 시스템 구현
- 작업지시서 모델 설계
- 품질관리 시스템
- 단계별 진행 관리

### Week 4: 설비 관리 시스템
- 설비 등록 및 관리
- 정비 기록 시스템
- 고장 관리 시스템

### Week 5: 대시보드 및 통계
- 실시간 대시보드
- 차트 시각화
- 통계 분석

### Week 6: 알림 및 최적화
- SignalR 실시간 알림
- 성능 최적화
- 배포 준비

## 🤝 기여

1. Fork the Project
2. Create your Feature Branch (`git checkout -b feature/AmazingFeature`)
3. Commit your Changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the Branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## 📄 라이선스

이 프로젝트는 MIT 라이선스 하에 배포됩니다. 자세한 내용은 `LICENSE` 파일을 참조하세요.

## 📞 연락처

- **이름**: [Your Name]
- **이메일**: [your.email@example.com]
- **GitHub**: [https://github.com/yourusername]

## 🙏 감사의 말

- React 팀 - 훌륭한 프론트엔드 프레임워크
- Microsoft - ASP.NET Core 및 Entity Framework
- 모든 오픈소스 기여자들

---

**이 프로젝트는 SI 업계에서 요구하는 실무 수준의 기능들을 구현한 포트폴리오 프로젝트입니다.**
