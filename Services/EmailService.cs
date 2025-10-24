using MailKit.Net.Smtp;
using MimeKit;
using TodoAPI.Models;

namespace TodoAPI.Services
{
    public interface IEmailService
    {
        Task SendDueDateReminderEmailAsync(string toEmail, string userName, string todoTitle, DateTime dueDate);
        Task SendTodoCompletedEmailAsync(string toEmail, string userName, string todoTitle);
        Task SendWelcomeEmailAsync(string toEmail, string userName);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendDueDateReminderEmailAsync(string toEmail, string userName, string todoTitle, DateTime dueDate)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("Todo App", _configuration["EmailSettings:FromEmail"] ?? "noreply@todoapp.com"));
                message.To.Add(new MailboxAddress(userName, toEmail));
                message.Subject = $"⏰ Todo 마감일 알림: {todoTitle}";

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = $@"
                    <html>
                    <head>
                        <style>
                            body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                            .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                            .header {{ background-color: #ff6b6b; color: white; padding: 20px; text-align: center; border-radius: 8px 8px 0 0; }}
                            .content {{ background-color: #f8f9fa; padding: 30px; border-radius: 0 0 8px 8px; }}
                            .todo-title {{ font-size: 1.2em; font-weight: bold; color: #2c3e50; margin-bottom: 15px; }}
                            .due-date {{ background-color: #fff3cd; border: 1px solid #ffeaa7; padding: 15px; border-radius: 5px; margin: 20px 0; }}
                            .footer {{ text-align: center; margin-top: 30px; color: #6c757d; font-size: 0.9em; }}
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <div class='header'>
                                <h1>⏰ Todo 마감일 알림</h1>
                            </div>
                            <div class='content'>
                                <p>안녕하세요, <strong>{userName}</strong>님!</p>
                                <p>등록하신 Todo의 마감일이 다가왔습니다.</p>
                                
                                <div class='todo-title'>
                                    📝 {todoTitle}
                                </div>
                                
                                <div class='due-date'>
                                    <strong>마감일:</strong> {dueDate:yyyy년 MM월 dd일 (ddd)} {dueDate:HH:mm}
                                </div>
                                
                                <p>Todo를 완료하시거나 일정을 조정해 주세요.</p>
                                <p><a href='http://localhost:3000/todos' style='background-color: #007bff; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Todo 관리하러 가기</a></p>
                            </div>
                            <div class='footer'>
                                <p>이 이메일은 Todo App에서 자동으로 발송되었습니다.</p>
                                <p>문의사항이 있으시면 관리자에게 연락해 주세요.</p>
                            </div>
                        </div>
                    </body>
                    </html>";

                message.Body = bodyBuilder.ToMessageBody();

                await SendEmailAsync(message);
                _logger.LogInformation($"마감일 알림 이메일 발송 완료 - 수신자: {toEmail}, Todo: {todoTitle}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"마감일 알림 이메일 발송 실패 - 수신자: {toEmail}, Todo: {todoTitle}");
                throw;
            }
        }

        public async Task SendTodoCompletedEmailAsync(string toEmail, string userName, string todoTitle)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("Todo App", _configuration["EmailSettings:FromEmail"] ?? "noreply@todoapp.com"));
                message.To.Add(new MailboxAddress(userName, toEmail));
                message.Subject = $"✅ Todo 완료 축하: {todoTitle}";

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = $@"
                    <html>
                    <head>
                        <style>
                            body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                            .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                            .header {{ background-color: #28a745; color: white; padding: 20px; text-align: center; border-radius: 8px 8px 0 0; }}
                            .content {{ background-color: #f8f9fa; padding: 30px; border-radius: 0 0 8px 8px; }}
                            .todo-title {{ font-size: 1.2em; font-weight: bold; color: #2c3e50; margin-bottom: 15px; }}
                            .celebration {{ background-color: #d4edda; border: 1px solid #c3e6cb; padding: 15px; border-radius: 5px; margin: 20px 0; text-align: center; }}
                            .footer {{ text-align: center; margin-top: 30px; color: #6c757d; font-size: 0.9em; }}
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <div class='header'>
                                <h1>🎉 Todo 완료 축하!</h1>
                            </div>
                            <div class='content'>
                                <p>안녕하세요, <strong>{userName}</strong>님!</p>
                                <p>축하합니다! Todo를 성공적으로 완료하셨습니다.</p>
                                
                                <div class='todo-title'>
                                    ✅ {todoTitle}
                                </div>
                                
                                <div class='celebration'>
                                    <h3>🎊 잘하셨습니다! 🎊</h3>
                                    <p>다음 Todo도 화이팅하세요!</p>
                                </div>
                                
                                <p><a href='http://localhost:3000/todos' style='background-color: #28a745; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>다음 Todo 보러 가기</a></p>
                            </div>
                            <div class='footer'>
                                <p>이 이메일은 Todo App에서 자동으로 발송되었습니다.</p>
                                <p>계속해서 생산적인 하루 되세요!</p>
                            </div>
                        </div>
                    </body>
                    </html>";

                message.Body = bodyBuilder.ToMessageBody();

                await SendEmailAsync(message);
                _logger.LogInformation($"Todo 완료 축하 이메일 발송 완료 - 수신자: {toEmail}, Todo: {todoTitle}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Todo 완료 축하 이메일 발송 실패 - 수신자: {toEmail}, Todo: {todoTitle}");
                throw;
            }
        }

        public async Task SendWelcomeEmailAsync(string toEmail, string userName)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("Todo App", _configuration["EmailSettings:FromEmail"] ?? "noreply@todoapp.com"));
                message.To.Add(new MailboxAddress(userName, toEmail));
                message.Subject = "🎉 Todo App에 오신 것을 환영합니다!";

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = $@"
                    <html>
                    <head>
                        <style>
                            body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                            .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                            .header {{ background-color: #007bff; color: white; padding: 20px; text-align: center; border-radius: 8px 8px 0 0; }}
                            .content {{ background-color: #f8f9fa; padding: 30px; border-radius: 0 0 8px 8px; }}
                            .welcome {{ text-align: center; margin: 20px 0; }}
                            .features {{ margin: 20px 0; }}
                            .feature {{ margin: 10px 0; padding: 10px; background-color: white; border-radius: 5px; }}
                            .footer {{ text-align: center; margin-top: 30px; color: #6c757d; font-size: 0.9em; }}
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <div class='header'>
                                <h1>🎉 Todo App에 오신 것을 환영합니다!</h1>
                            </div>
                            <div class='content'>
                                <div class='welcome'>
                                    <h2>안녕하세요, <strong>{userName}</strong>님!</h2>
                                    <p>Todo App에 가입해 주셔서 감사합니다.</p>
                                </div>
                                
                                <div class='features'>
                                    <h3>📋 주요 기능</h3>
                                    <div class='feature'>📝 Todo 생성 및 관리</div>
                                    <div class='feature'>📊 진행 상황 대시보드</div>
                                    <div class='feature'>📅 캘린더 뷰</div>
                                    <div class='feature'>🔔 실시간 알림</div>
                                    <div class='feature'>📧 이메일 알림</div>
                                </div>
                                
                                <p><a href='http://localhost:3000' style='background-color: #007bff; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Todo App 시작하기</a></p>
                            </div>
                            <div class='footer'>
                                <p>이 이메일은 Todo App에서 자동으로 발송되었습니다.</p>
                                <p>궁금한 점이 있으시면 언제든 문의해 주세요!</p>
                            </div>
                        </div>
                    </body>
                    </html>";

                message.Body = bodyBuilder.ToMessageBody();

                await SendEmailAsync(message);
                _logger.LogInformation($"환영 이메일 발송 완료 - 수신자: {toEmail}, 사용자: {userName}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"환영 이메일 발송 실패 - 수신자: {toEmail}, 사용자: {userName}");
                throw;
            }
        }

        private async Task SendEmailAsync(MimeMessage message)
        {
            using var client = new SmtpClient();
            
            // 개발 환경에서는 실제 이메일 발송을 시뮬레이션
            if (_configuration["EmailSettings:IsDevelopment"] == "true")
            {
                _logger.LogInformation($"개발 환경 - 이메일 발송 시뮬레이션: {message.Subject}");
                await Task.Delay(100); // 실제 발송 시뮬레이션
                return;
            }

            try
            {
                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];

                await client.ConnectAsync(smtpHost, smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(smtpUsername, smtpPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "이메일 발송 중 오류 발생");
                throw;
            }
        }
    }
}
