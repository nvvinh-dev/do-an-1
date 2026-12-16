# SmartRent System

Hệ thống Quản lý và Cho thuê Phòng trọ — nền tảng web kết nối Chủ trọ và Người thuê, số hóa toàn bộ vòng đời thuê trọ từ tìm phòng đến trả phòng và tất toán tiền cọc.

| | |
|---|---|
| **Môn học** | Đồ án 1 |
| **Thành viên** | Giang, Vinh (02 thành viên) |
| **Thời gian** | Tối đa 2.5 tháng |
| **Nền tảng** | Ứng dụng Web (cả ba vai trò dùng chung một web app, giao diện phân hóa theo vai trò) |

---

## 1. Bài toán

Hoạt động cho thuê phòng trọ quy mô nhỏ và vừa hiện vận hành gần như thủ công: đăng tin rời rạc trên mạng xã hội, hợp đồng giấy hoặc thỏa thuận miệng, chốt điện nước bằng sổ tay, tính hóa đơn bằng tay hoặc Excel, thu tiền không có chứng từ tập trung.

Ba nỗi đau lớn nhất mà hệ thống nhắm tới:

1. **Tranh chấp tiền bạc** — không có dữ liệu đối chứng về chỉ số điện nước, tiền cọc và lịch sử thanh toán.
2. **Rủi ro lừa đảo** — không có cơ chế xác minh chủ trọ và tin đăng.
3. **Mất thời gian** — các thao tác lặp lại hàng tháng: chốt số, tính tiền, nhắc nợ.

---

## 2. Mục tiêu nghiệp vụ

| ID | Mục tiêu | Tiêu chí thành công |
|---|---|---|
| **G-01** | Loại bỏ tranh chấp về chỉ số điện nước và hóa đơn | 100% hóa đơn lưu đủ chỉ số cũ/mới, đơn giá áp dụng và thời điểm chốt; người thuê xem được toàn bộ lịch sử |
| **G-02** | Loại bỏ tranh chấp về tiền cọc | 100% hợp đồng ghi nhận số tiền cọc; mọi khấu trừ khi thanh lý đều có dòng chi tiết kèm lý do |
| **G-03** | Giảm thời gian lập hóa đơn hàng tháng | Từ ~2–3 phút/phòng xuống dưới 30 giây/phòng |
| **G-04** | Giảm rủi ro tin đăng giả mạo | 100% tài khoản Chủ trọ được Admin duyệt hồ sơ trước khi đăng tin |
| **G-05** | Tăng khả năng truy vết khi có khiếu nại | Mọi thao tác ảnh hưởng tới tiền đều có nhật ký không thể sửa xóa |
| **G-06** | Rút ngắn thời gian tìm phòng phù hợp | Tìm được danh sách phù hợp trong ≤ 3 thao tác hoặc 1 câu hỏi ngôn ngữ tự nhiên |

---

## 3. Vai trò người dùng

| Vai trò | Phạm vi hoạt động |
|---|---|
| **Admin** | Duyệt hồ sơ đăng ký Chủ trọ; quản lý tài khoản (khóa/mở khóa/cảnh cáo); ẩn tin vi phạm; xử lý khiếu nại; xem dashboard tổng quan; tra cứu nhật ký hệ thống |
| **Chủ trọ** | Quản lý khu trọ và phòng trọ; đăng/ẩn tin; xử lý yêu cầu thuê; lập hợp đồng và ghi nhận cọc; chốt chỉ số điện nước, phát hành hóa đơn, xác nhận thanh toán; xử lý sự cố; gia hạn, chấm dứt hợp đồng và tất toán cọc; xem dashboard doanh thu |
| **Người thuê** | Tìm và xem phòng; đặt lịch xem phòng; gửi yêu cầu thuê; nộp cọc và xác nhận hợp đồng; xem hóa đơn, báo đã thanh toán kèm minh chứng; báo sự cố; tạo hồ sơ ở ghép; gửi khiếu nại |
| **Trợ lý AI** | Tìm kiếm bằng ngôn ngữ tự nhiên, tra cứu, giải thích điểm phù hợp ở ghép, hướng dẫn sử dụng |

**Ranh giới quyền hạn của AI:** AI là **read-only** trong mọi luồng nghiệp vụ lõi. AI không duyệt tài khoản, không đổi giá, không tạo/xóa hợp đồng, không xác nhận thanh toán, và chỉ trả về dữ liệu có thật trong hệ thống.

**Giới hạn quyền của Admin:** Admin không có quyền tạo/sửa/xóa hợp đồng, hóa đơn hay xác nhận thanh toán thay Chủ trọ. Quyền đọc dữ liệu tài chính của người dùng chỉ mở với các bản ghi được liên kết trong một khiếu nại đang mở, và mỗi lần truy cập đều bị ghi nhật ký.

---

## 4. Quy trình nghiệp vụ

| Mã | Quy trình |
|---|---|
| **BP-01** | Đăng ký, xác thực và phê duyệt Chủ trọ |
| **BP-02** | Quản lý Khu trọ và Phòng trọ |
| **BP-03** | Đăng tin cho thuê và kiểm duyệt |
| **BP-04** | Tìm kiếm phòng (bộ lọc và AI) |
| **BP-05** | Đặt lịch xem phòng |
| **BP-06** | Yêu cầu thuê, đặt cọc và lập Hợp đồng |
| **BP-07** | Quản lý Hóa đơn và Thanh toán |
| **BP-08** | Báo cáo Sự cố và Sửa chữa |
| **BP-09** | Gia hạn Hợp đồng |
| **BP-10** | Chấm dứt Hợp đồng, Trả phòng và Tất toán tiền cọc |
| **BP-11** | Tìm người ở ghép |
| **BP-12** | Tương tác với Trợ lý AI |
| **BP-13** | Báo cáo, Khiếu nại và Xử lý vi phạm |

---

## 5. Quy tắc nghiệp vụ cốt lõi

Các quy tắc chi phối thiết kế dữ liệu và luồng xử lý:

- **Chốt cứng giá theo hợp đồng.** Giá thuê, đơn giá điện/nước và phí dịch vụ được chốt vào Hợp đồng tại thời điểm tạo. Chủ trọ đổi giá ở mức Phòng sau đó không ảnh hưởng tới hợp đồng đang hiệu lực và hóa đơn đã phát hành.
- **Một phòng, một hợp đồng.** Tại một thời điểm, một Phòng chỉ có tối đa một Hợp đồng ở trạng thái *Đang hiệu lực*, *Sắp hết hạn* hoặc *Đang thanh lý*.
- **Một hợp đồng, một người đứng tên.** Những người khác ở trong phòng được ghi nhận là *Người ở cùng* — có thông tin nhưng không có nghĩa vụ trên hệ thống.
- **Tiền cọc là điều kiện hiệu lực.** Mọi hợp đồng bắt buộc ghi nhận số tiền cọc, có thể bằng 0. Hợp đồng chỉ *Đang hiệu lực* khi Người thuê đã đồng ý điều khoản **và**, nếu cọc lớn hơn 0, Chủ trọ đã xác nhận nhận đủ cọc. Ngoài trường hợp Người thuê hủy hợp đồng trước ngày bắt đầu, cọc chỉ được khấu trừ qua Hóa đơn thanh lý, mỗi khoản khấu trừ là một dòng riêng có lý do.
- **Chỉ số điện nước liên tục.** Tiền điện/nước = (chỉ số mới − chỉ số cũ) × đơn giá đã chốt. Chỉ số cũ của một kỳ bắt buộc bằng chỉ số mới của kỳ liền trước; kỳ đầu tiên lấy chỉ số lúc bàn giao ghi trong Hợp đồng. Hệ thống từ chối lưu khi chỉ số mới nhỏ hơn chỉ số cũ.
- **Hóa đơn đã thanh toán là bất biến.** Chỉ hóa đơn mới nhất chưa thanh toán của hợp đồng mới được sửa hoặc hủy. Sai sót ở hóa đơn không còn sửa được thì điều chỉnh bằng một dòng *Điều chỉnh* có mô tả, đặt ở hóa đơn kỳ kế tiếp hoặc Hóa đơn thanh lý. Mỗi hợp đồng chỉ có một hóa đơn chưa hủy cho mỗi kỳ; kỳ do hệ thống xác định theo tháng.
- **Không xóa cứng dữ liệu tài chính.** Phòng hoặc Khu trọ đã từng phát sinh Hợp đồng hoặc Hóa đơn chỉ được chuyển sang trạng thái *Lưu trữ*, không được xóa vĩnh viễn.
- **Nhật ký không thể sửa xóa.** Mọi thao tác ảnh hưởng tới tiền hoặc quyền đều ghi nhật ký gồm người thực hiện, thời điểm, giá trị trước và sau — kể cả Admin cũng không sửa được.
- **Phân quyền theo sở hữu.** Chủ trọ chỉ thao tác trên dữ liệu thuộc khu trọ của mình; Người thuê chỉ xem được hợp đồng, hóa đơn và sự cố của chính mình.
- **Hệ thống hoạt động độc lập với AI.** Khi dịch vụ AI không khả dụng, hệ thống chỉ mất tính năng hỗ trợ, không mất chức năng nghiệp vụ.

---

## 6. Ranh giới hệ thống

### Trong phạm vi

Đăng ký/đăng nhập và phân quyền theo vai trò · Admin duyệt hồ sơ Chủ trọ và quản lý người dùng · Quản lý khu trọ, phòng trọ, trạng thái khai thác và hiển thị · Tìm kiếm bằng bộ lọc và bằng ngôn ngữ tự nhiên · Đặt lịch xem phòng · Yêu cầu thuê, tiền cọc, hợp đồng · Gia hạn hợp đồng · Chốt chỉ số, hóa đơn, ghi nhận và xác nhận thanh toán · Hiển thị mã VietQR của Chủ trọ để người thuê chuyển khoản · Chấm dứt hợp đồng, hóa đơn thanh lý, tất toán cọc · Sự cố và sửa chữa có xác nhận hai chiều · Hồ sơ ở ghép, điểm phù hợp và giải thích bằng AI · Trợ lý AI tra cứu · Thông báo trong ứng dụng · Nhật ký hệ thống · Dashboard cho cả ba vai trò · Báo cáo, khiếu nại và xử lý vi phạm.

### Ngoài phạm vi

| # | Nội dung loại trừ | Lý do |
|---|---|---|
| 1 | Tích hợp cổng thanh toán trực tuyến và đối soát tự động với ngân hàng | Hệ thống chỉ hiển thị mã VietQR của chủ trọ để hỗ trợ chuyển khoản; việc ghi nhận vẫn là: người thuê báo đã trả kèm minh chứng → chủ trọ xác nhận |
| 2 | Đồng thuê (nhiều người cùng đứng tên) và chia hóa đơn giữa bạn cùng phòng | Làm phình mô hình dữ liệu và luồng thanh toán |
| 3 | Chữ ký số và giá trị pháp lý của hợp đồng | Cần hạ tầng pháp lý và chứng thư số |
| 4 | Khai báo tạm trú tạm vắng với cơ quan công an | Cần tích hợp hệ thống cơ quan nhà nước |
| 5 | AI tự động ra quyết định nghiệp vụ | Rủi ro nghiệp vụ không chấp nhận được |
| 6 | Ứng dụng di động native (Android/iOS) | Nền tảng chốt là Web |
| 7 | Nhắn tin trực tiếp giữa Chủ trọ và Người thuê | Là một hệ thống con riêng, vượt quỹ thời gian |
| 8 | Đánh giá, xếp hạng chủ trọ/người thuê | Cần khối lượng người dùng thật mới có ý nghĩa |
| 9 | Tách "Tin đăng" thành thực thể riêng | Phòng đang hiển thị chính là tin đăng |
| 10 | Quản lý tài sản/nội thất chi tiết trong phòng | Hư hỏng xử lý ở mức mô tả tự do trong hóa đơn thanh lý |

---

## 7. Phân kỳ triển khai

Với 02 thành viên và 2.5 tháng, phạm vi in-scope là rất lớn. Thứ tự triển khai bám sát phân kỳ dưới đây.

**Phase 1 — Core (~60% quỹ thời gian).** Mục tiêu: một vòng đời thuê phòng chạy được trọn vẹn từ đầu đến cuối.

> BP-01 · BP-02 · BP-03 · BP-04 (chỉ bộ lọc truyền thống, chưa có AI) · BP-06 · BP-07 (gồm thanh toán một phần và theo dõi công nợ) · BP-10 · thông báo cho sự kiện mức Cao · nhật ký hệ thống · dashboard cơ bản cho 3 vai trò.
>
> Phase 1 **phải** bao gồm tiền cọc và thanh lý — đây là nỗi đau chính của người dùng.

**Phase 2 — Value-added (~30%).** BP-04 A1 (tìm kiếm NLP) · BP-08 · BP-11 · BP-12 · BP-13 · dashboard nâng cao.

**Phase 3 — Nếu còn thời gian (~10%).** BP-05 · BP-09 · tách Tin đăng thành thực thể riêng.

**Nguyên tắc dừng:** Không bắt đầu Phase 2 khi Phase 1 chưa chạy được end-to-end trên dữ liệu thật. Nếu buộc phải cắt, cắt từ Phase 3 lên.

---

## 8. Yêu cầu chất lượng

| ID | Yêu cầu |
|---|---|
| **QR-01** | Mọi con số tiền hiển thị cho Người thuê phải kèm cách tính (chỉ số cũ, chỉ số mới, đơn giá) |
| **QR-02** | Dữ liệu tài chính không được xóa cứng trong bất kỳ hoàn cảnh nào |
| **QR-03** | Nhật ký hệ thống không sửa xóa được, kể cả bởi Admin |
| **QR-04** | Ảnh giấy tờ nhân thân chỉ hiển thị cho Admin trong quá trình duyệt hồ sơ |
| **QR-05** | Giao diện dùng được trên màn hình rộng từ 360px |
| **QR-06** | Mọi thao tác không thể hoàn tác phải có bước xác nhận rõ ràng |
| **QR-07** | Thông tin liên hệ cá nhân chỉ tiết lộ khi có cơ sở nghiệp vụ: yêu cầu thuê đã được duyệt, hợp đồng chưa kết thúc, lịch hẹn đã xác nhận, kết nối ở ghép đã đồng thuận |

---

## 9. Công nghệ định hướng

| Lớp | Công nghệ |
|---|---|
| **Backend** | ASP.NET Core Web API, Entity Framework Core, ASP.NET Identity, FluentValidation, Serilog, Swagger/OpenAPI |
| **Database** | Supabase (PostgreSQL hosting), EFCore.NamingConventions |
| **Lưu trữ file** | Supabase Storage, gọi qua `HttpClient` |
| **Gửi email** | SMTP Gmail, MailKit |
| **Trợ lý AI** | Google Gemini API, gọi qua `HttpClient` |
| **Authentication** | JWT Authentication |
| **Frontend** | React + TypeScript, Tailwind CSS, shadcn/ui (Radix UI), lucide-react, React Router, React Hook Form, TanStack Query, Axios, qrcode (vẽ mã VietQR) |
| **Kiến trúc** | Web không truy cập database trực tiếp, giao tiếp hoàn toàn qua Backend API |
| **Kiểm thử** | xUnit (backend), Vitest và Playwright (frontend), Postman (API), GitHub Actions (build, test, lint mỗi PR) |
| **Công cụ** | Trello (tiến độ), GitHub (mã nguồn), PlantUML (thiết kế CSDL/UML) |

**Nguyên tắc kiểm soát phạm vi:** Không tự ý thêm chức năng nằm ngoài nghiệp vụ. Mọi chức năng mới phải có cơ sở từ nghiệp vụ, yêu cầu của hệ thống hoặc tiêu chí môn học.

---

## 10. Cấu trúc thư mục

```
SmartRent_System/
├── .github/workflows/                   # Kiểm tra tự động mỗi PR (GitHub Actions)
├── backend/
│   ├── SmartRent.slnx
│   ├── src/
│   │   ├── SmartRent.Api/              # Controller, service, cấu hình, JWT
│   │   │   ├── Controllers/
│   │   │   ├── Services/               # Service điều phối nghiệp vụ
│   │   │   ├── Contracts/              # Kiểu dữ liệu vào/ra của API
│   │   │   ├── Validators/             # Kiểm tra dữ liệu đầu vào (FluentValidation)
│   │   │   └── Data/                   # Dữ liệu tĩnh: danh mục tỉnh/thành – phường/xã (locations.json), danh mục trường (schools.json)
│   │   ├── SmartRent.Domain/           # Entity, quy tắc nghiệp vụ
│   │   │   ├── Entities/
│   │   │   └── Enums/
│   │   └── SmartRent.Infrastructure/   # EF Core, truy cập dữ liệu
│   │       ├── Identity/               # Tài khoản và vai trò
│   │       ├── Persistence/            # DbContext, migration, ghi nhật ký và thông báo
│   │       ├── Email/                  # Gửi email qua SMTP
│   │       └── Storage/                # Lưu trữ file trên Supabase Storage
│   └── tests/
│       └── SmartRent.UnitTests/
├── frontend/                            # React + TypeScript + Tailwind
│   ├── e2e/                             # Kiểm thử đầu-cuối (Playwright) và script dữ liệu mẫu
│   └── src/
│       ├── assets/                      # Ảnh, icon, font
│       ├── components/                  # Thành phần giao diện riêng của SmartRent, ghép từ components/ui
│       │   └── ui/                      # Component của shadcn/ui, thêm bằng CLI
│       ├── layouts/                     # Khung trang: header, sidebar theo từng vai trò
│       ├── pages/                       # Mỗi màn hình một file, chia thư mục con theo vai trò
│       │   ├── public/                  # Khách: trang chủ, tìm phòng, chi tiết phòng
│       │   ├── auth/                    # Đăng ký, đăng nhập, mật khẩu
│       │   ├── tenant/                  # Người thuê
│       │   ├── landlord/                # Chủ trọ
│       │   ├── admin/                   # Admin
│       │   └── shared/                  # Dùng chung mọi vai trò: thông báo, hồ sơ cá nhân
│       ├── services/                    # Hàm gọi API, nhóm theo nghiệp vụ
│       ├── types/                       # Kiểu dữ liệu TypeScript của request/response, nhóm theo nghiệp vụ
│       ├── hooks/                       # Custom hook
│       ├── lib/                         # Cấu hình gọi API (axios), hàm cn() của shadcn
│       ├── utils/                       # Hàm tiện ích: định dạng tiền, ngày
│       └── App.tsx                      # Khai báo toàn bộ route (URL → trang)
└── docs/                                # Tài liệu phân tích và thiết kế — repo riêng do-an-1-docs (mục 14)
    └── postman/                         # Bộ Postman kiểm thử API, không chứa mật khẩu hay token
```

**Danh mục đơn vị hành chính** (`backend/src/SmartRent.Api/Data/locations.json`) lấy từ web service của Cục Thống kê (https://danhmuchanhchinh.nso.gov.vn/DMDVHC.asmx, thao tác `DanhMucTinh` và `DanhMucPhuongXa`) tính đến ngày 06/10/2026: 34 tỉnh/thành, 3.321 phường/xã/đặc khu, khớp trang thống kê số lượng của cùng nguồn. Tên giữ nguyên như nguồn, chỉ bỏ khoảng trắng thừa và chuẩn hóa Unicode về dạng NFC; tỉnh/thành và phường/xã xếp theo mã. Danh mục chính thức thay đổi thì tải lại từ nguồn này.

**Danh mục trường** (`backend/src/SmartRent.Api/Data/schools.json`) cho ô chọn trường ở hồ sơ ở ghép (FR-112) lấy từ các bảng và danh sách của bài "Danh sách trường đại học, học viện và cao đẳng tại Việt Nam" trên Wikipedia tiếng Việt, bản ngày 23/11/2026: 686 trường, gồm 334 đại học, học viện, trường thành viên, phân hiệu và 352 trường cao đẳng; không lấy trường dự bị đại học. Trường thành viên ghi kèm đại học chủ quản ("Trường Đại học Công nghệ Thông tin – ĐHQG TP.HCM"). Mã trường là tên trường bỏ dấu, chữ thường, nối bằng gạch ngang, vì trường cao đẳng không có mã tuyển sinh thống nhất; đã lưu vào hồ sơ nên **không đổi mã** của trường đã có khi cập nhật danh mục, chỉ thêm trường mới. Tên viết tắt lấy từ cột Viết tắt của bài. Tên chuẩn hóa Unicode về dạng NFC. Danh mục chưa đủ mọi trường, nhất là trường cao đẳng: người dùng chọn Trường khác rồi gõ tên.

**Nguyên tắc sắp xếp file:** mỗi thư mục chỉ chứa một loại code, và tên file ghép từ **chức năng nghiệp vụ + vai trò của file** — nhìn tên là biết file thuộc chức năng nào, làm nhiệm vụ gì. Không đặt tên chung chung như `Helper`, `Utils`, `Common`.

| Loại file | Quy ước tên | Ví dụ |
|---|---|---|
| Backend (C#) | PascalCase, mỗi file một class (hoặc interface, enum) và tên file trùng tên class. Riêng `Contracts/` và `Validators/` gom các kiểu cùng nghiệp vụ vào một file tên *nghiệp vụ* + `Contracts` / `Validators` | `AuthController.cs`, `AuthService.cs`, `ContractStatus.cs`, `AuthContracts.cs`, `AuthValidators.cs` |
| Trang (`pages/`) | PascalCase, hậu tố `Page` | `LoginPage.tsx`, `LandlordApplicationPage.tsx` |
| Component, layout | PascalCase | `RoomCard.tsx`, `AdminLayout.tsx` |
| Gọi API (`services/`) | camelCase, hậu tố `Service` | `authService.ts`, `landlordApplicationService.ts` |
| Kiểu dữ liệu (`types/`) | camelCase, hậu tố `Types`, cùng nghiệp vụ với file service | `authTypes.ts`, `invoiceTypes.ts` |
| Hook (`hooks/`) | camelCase, tiền tố `use` | `useCurrentUser.ts` |
| Tiện ích (`utils/`) | camelCase, nêu rõ việc làm | `formatCurrency.ts`, `formatDate.ts` |

**Import trong frontend:** file trong `frontend/src/` import nhau qua alias `@/` (trỏ tới `src/`), ví dụ `import { api } from '@/lib/api'`; không dùng đường dẫn tương đối `./`, `../`. Alias khai báo ở `tsconfig.json`, `tsconfig.app.json` và `vite.config.ts` (`docs/design-system.md` mục 10).

**Chữ hiển thị cho người dùng viết tiếng Việt có dấu:** `detail` của lỗi trả về, tiêu đề và nội dung thông báo, tiêu đề và nội dung email, dữ liệu danh mục. Log và thông báo lỗi cấu hình dành cho lập trình viên (thiếu secret, lỗi gọi Supabase Storage) không bắt buộc có dấu. Commit message vẫn viết không dấu (mục 11).

**Quy tắc phụ thuộc giữa các tầng:**

```
Api  ──►  Infrastructure  ──►  Domain
 └──────────────────────────────►┘
```

`Domain` không phụ thuộc vào tầng nào khác — mọi thứ hướng vào nó.

---

## 11. Quy ước Git

**Nhánh:**

| Nhánh | Vai trò |
|---|---|
| `main` | Luôn ở trạng thái chạy được; là bản dùng để nộp. Không push thẳng, chỉ nhận merge từ `develop` |
| `develop` | Nhánh tích hợp, nơi các nhánh công việc gộp vào |
| Nhánh công việc | Tách từ `develop`, merge về `develop` qua Pull Request |

**Tiền tố nhánh công việc:**

| Tiền tố | Dùng khi |
|---|---|
| `feat/` | Thêm tính năng mới |
| `fix/` | Sửa lỗi |
| `docs/` | Chỉ sửa tài liệu |
| `chore/` | Cấu hình, dọn dẹp |

**Kích thước một nhánh:** mỗi **thẻ trên board Trello** là một nhánh và một Pull Request, mở ngay khi thẻ xong — không dồn nhiều thẻ hay cả một BP vào một PR, vì PR lớn rất khó duyệt. Tên nhánh theo việc của thẻ, ví dụ `feat/bp07-chi-so-cu-ky-ke-tiep`.

**Thẻ phụ thuộc thẻ chưa merge:** nhánh tách từ nhánh của thẻ trước thay vì từ `develop`, và PR đặt base là nhánh đó để người duyệt chỉ thấy phần của thẻ mới. PR trước merge xong thì đổi base của PR sau sang `develop`.

Nhánh nên sống không quá vài ngày. Nhánh sống lâu hơn sẽ lệch xa `develop` và xung đột khi merge.

**Pull Request:** bắt buộc với nhánh `feat/` và `fix/` — phải được người còn lại duyệt trước khi merge, và **không ai merge PR của chính mình**. Với `docs/` và `chore/` — sửa tài liệu, đổi cấu hình lặt vặt — được commit thẳng vào `develop`, không cần PR.

**Trước khi mở PR**, kéo code mới nhất về nhánh của mình để tự xử lý xung đột, không đẩy phần rắc rối sang người duyệt:

```bash
git pull origin develop
```

**Commit message:** theo Conventional Commits, dạng `<type>: mo ta ngan`, với `type` thuộc `feat` / `fix` / `docs` / `chore` / `refactor` / `test`. Phần mô tả viết tiếng Việt không dấu, chữ thường, không có dấu chấm cuối câu.

```
feat: them chuc nang dat coc
fix: sua loi tinh tien dien khi chi so bang nhau
docs: cap nhat erd cho bang hop dong
```

**Vòng lặp hằng ngày:**

```bash
git checkout develop
git pull
git checkout -b feat/ten-viec
git add .
git commit -m "feat: mo ta ngan"
git push -u origin feat/ten-viec
```

Sau đó mở Pull Request trên GitHub để người còn lại duyệt.

**Quy tắc migration:** tại một thời điểm **chỉ một người** được chạy `dotnet ef migrations add`, và phải báo cho người kia trước. Người còn lại `git pull` lấy migration mới nhất rồi mới đổi schema. File snapshot của EF Core là code sinh tự động — xung đột ở file này rất khó gỡ. Vì hai người dùng chung một database, người chạy migration cũng là người chạy `dotnet ef database update`.

**Không gắn attribution AI vào commit và pull request** — không có dòng `Co-Authored-By` của AI, không có dòng ghi công cụ trong mô tả PR.

---

## 12. Cấu hình và chạy dự án

Yêu cầu môi trường: .NET SDK 10, Node.js 24 (bản CI dùng).

### 12.1 Cấu hình secret

Chuỗi kết nối database và khóa ký JWT **không nằm trong repository**. Mỗi người tự đặt trên máy mình bằng User Secrets — dữ liệu lưu ngoài thư mục dự án nên không có nguy cơ commit nhầm:

```bash
cd backend/src/SmartRent.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=<host>;Database=postgres;Username=<user>;Password=<password>"
dotnet user-secrets set "Jwt:Key" "<chuoi-ngau-nhien-toi-thieu-32-ky-tu>"
dotnet user-secrets set "Seed:AdminEmail" "<email-quan-tri>"
dotnet user-secrets set "Seed:AdminPassword" "<mat-khau-quan-tri>"
```

Ngoài ra cần thêm các giá trị cho Supabase Storage và gửi email:

```bash
dotnet user-secrets set "Supabase:Url" "https://<project-id>.supabase.co"
dotnet user-secrets set "Supabase:ServiceRoleKey" "<service-role-key>"
dotnet user-secrets set "Smtp:User" "<dia-chi-gmail>"
dotnet user-secrets set "Smtp:AppPassword" "<app-password-16-ky-tu>"
```

Phase 2 thêm khóa gọi Google Gemini. Thiếu khóa này thì ứng dụng vẫn chạy, chỉ phần AI báo không dùng được:

```bash
dotnet user-secrets set "Gemini:ApiKey" "<api-key>"
```

`Gemini:ApiKey` tạo trong Google AI Studio. Hạn mức gọi tính theo từng project, nên dùng một project riêng cho buổi demo. Tên model đặt ở `Gemini:Model` trong `appsettings.json`.

Khi chạy thử hằng ngày, đặt `Gemini:UseFake` là `true` để dùng bản AI giả trả kết quả cố định, không gọi Gemini và không tốn hạn mức:

```bash
dotnet user-secrets set "Gemini:UseFake" "true"
```

Cổng thanh toán giả lập (BR-29) mặc định tắt (`PaymentGateway:Mode` = `Off` trong `appsettings.json`). Khi phát triển, bật cổng và đặt khóa ký kết quả — chuỗi ngẫu nhiên tối thiểu 32 ký tự, mỗi máy một khóa riêng:

```bash
dotnet user-secrets set "PaymentGateway:Mode" "Mock"
dotnet user-secrets set "PaymentGateway:HashSecret" "<chuoi-ngau-nhien-toi-thieu-32-ky-tu>"
```

Bật `Mock` mà thiếu `PaymentGateway:HashSecret` hoặc khóa ngắn hơn 32 ký tự thì ứng dụng không khởi động. Khi cổng tắt, nút thanh toán qua cổng không hiện và các endpoint của cổng trả `404`; VietQR và luồng báo đã thanh toán vẫn chạy như cũ.

`Supabase:ServiceRoleKey` lấy ở **Project Settings → API Keys**, phần `service_role`. Key này có toàn quyền trên database và storage — không bao giờ đưa vào frontend.

`Smtp:AppPassword` tạo tại tài khoản Google: bật xác minh 2 bước, rồi vào **Bảo mật → Mật khẩu ứng dụng**. Không dùng mật khẩu Gmail thường.

`Frontend:BaseUrl` là địa chỉ frontend, dùng để dựng đường dẫn trong email đặt lại mật khẩu. Giá trị trong `appsettings.json` là `http://localhost:5173`; chỉ cần đặt lại khi frontend chạy ở địa chỉ khác.

Hai giá trị `Seed:*` dùng để tạo tài khoản Admin đầu tiên khi ứng dụng khởi động lần đầu — không ai tự đăng ký làm Admin được. Thiếu chúng thì ứng dụng vẫn chạy nhưng bỏ qua bước tạo Admin. Mật khẩu phải có tối thiểu 8 ký tự, gồm chữ hoa, chữ thường, chữ số và ký tự đặc biệt.

Lấy thông số kết nối tại Supabase: **Project Settings → Database → Connection string**.

Hai thành viên **dùng chung một project Supabase** — cùng một database và cùng một Storage. Vì vậy phải tuân thủ quy tắc migration ở mục 11: một người chạy migration, người kia pull về trước khi đổi schema.

Ứng dụng **không khởi động được** nếu thiếu `ConnectionStrings:DefaultConnection` hoặc `Jwt:Key`. Đây là hành vi cố ý: thà dừng ngay còn hơn chạy với cấu hình sai. Thiếu các giá trị `Supabase:*` hoặc `Smtp:*` thì ứng dụng vẫn khởi động, nhưng các chức năng dùng tới file (tải file, hồ sơ Chủ trọ, khu trọ và phòng — kể cả chỉ xem) và gửi email đặt lại mật khẩu sẽ báo lỗi khi được gọi.

### 12.2 Chạy backend

```bash
cd backend
dotnet build
dotnet run --project src/SmartRent.Api
```

API chạy tại `http://localhost:5179`. Swagger UI ở `/swagger`.

### 12.3 Chạy frontend

```bash
cd frontend
npm install
npm run dev
```

Dev server đã cấu hình chuyển tiếp `/api` sang backend, nên frontend gọi thẳng đường dẫn tương đối, không cần ghi địa chỉ backend trong code.

### 12.4 Chạy test

```bash
cd backend
dotnet test
```

Frontend: `npm test` chạy unit test bằng Vitest cho các hàm trong `utils/`; `npx playwright test` chạy kiểm thử đầu-cuối bằng Playwright. Lần đầu trên một máy phải tải trình duyệt cho Playwright:

```bash
cd frontend
npm test
npx playwright install chromium   # chỉ lần đầu
npx playwright test
```

Kiểm thử đầu-cuối cần backend và frontend đang chạy, cùng biến môi trường chứa mật khẩu các tài khoản mẫu (`E2E_LANDLORD_PASSWORD`, `E2E_TENANT_PASSWORD`, `E2E_ADMIN_PASSWORD`). Dữ liệu mẫu tạo một lần bằng `frontend/e2e/seed.sql`, chạy trong Supabase SQL Editor (`docs/testing-strategy.md` mục 4.3).

---

## 13. Trạng thái hiện tại

**Backend:** solution 3 project và 1 project test (unit test cho phần Domain: hợp đồng, thông báo trả phòng, yêu cầu thuê, khu trọ, phòng, tính tiền và kỳ hóa đơn, phát hành, sửa và hủy hóa đơn định kỳ, báo, xác nhận và từ chối thanh toán, hóa đơn thanh lý, doanh thu theo tháng, quy đổi giờ Việt Nam); cấu hình JWT, rate limiting, Serilog, Swagger. Toàn bộ 18 entity của Phase 1 đã có, cùng sáu migration: `InitialPhase1` (25 bảng), `AddBankAccountDepositRefundAuditGuard` (tài khoản nhận tiền của Chủ trọ, thông tin hoàn cọc, trigger chặn sửa và xóa nhật ký hệ thống), `AddLandlordApplicationPendingUniqueIndex` (mỗi người một hồ sơ Chủ trọ chờ duyệt), `UpdateContractsAndRentalRequestsForBp06` (chỉ số đầu, bên hủy, bên gửi thông báo trả phòng và lý do giữ cọc của hợp đồng; unique index BR-27, BR-28 của yêu cầu thuê), `UpdateInvoicesPropertiesAndAmenityNames` (bỏ loại hóa đơn điều chỉnh, thêm ba trạng thái và bốn cột của hóa đơn thanh lý, unique index BR-17 bỏ qua hóa đơn đã hủy, mỗi hợp đồng một hóa đơn thanh lý; dòng hóa đơn trỏ về hóa đơn gốc; khu trọ bỏ quận/huyện, bắt buộc phường/xã; tên tiện ích có dấu) và `AddInvoiceRowVersion` (hóa đơn dùng cột hệ thống `xmin` làm concurrency token, không đổi cấu trúc bảng). Khi khởi động, ứng dụng tạo dữ liệu nền: 3 vai trò, tài khoản Admin đầu tiên và danh mục 16 tiện ích.

**BP-01 đã hiện thực ở backend:** đăng ký, đăng nhập, đổi và đặt lại mật khẩu, xem và sửa thông tin cá nhân, nộp và duyệt hồ sơ Chủ trọ, khóa và mở khóa tài khoản, khai báo tài khoản ngân hàng nhận tiền của Chủ trọ, tải file dùng chung.

**BP-02/03 đã hiện thực ở backend:** tạo, sửa, xem khu trọ của mình kèm số phòng theo trạng thái; danh mục tỉnh/thành – phường/xã (`GET /locations`) và kiểm tra địa chỉ khu trọ theo danh mục; thêm, sửa, xem phòng kèm phí dịch vụ, tiện ích và ghi nhật ký khi đổi giá (`SuaGiaPhong`); gắn tối đa 10 ảnh cho khu trọ và phòng, sắp thứ tự, ảnh đầu là ảnh đại diện; bật, tắt hiển thị tin (`isListed` theo BR-05); chuyển phòng giữa Trống và Bảo trì; lưu trữ phòng và khu trọ, tự từ chối yêu cầu thuê đang chờ và báo người thuê.

**BP-04 đã hiện thực ở backend:** tìm phòng công khai theo khoảng giá, khoảng diện tích, tỉnh/thành – phường/xã, tiện ích (tính cả tiện ích của khu trọ) và số người, sắp xếp theo giá hoặc diện tích, phân trang; chi tiết phòng công khai; danh mục tiện ích (`GET /amenities`). Chỉ phòng đủ điều kiện BR-05 xuất hiện — cùng một bộ lọc truy vấn với gửi yêu cầu thuê — và không có thông tin liên hệ hay tài khoản của Chủ trọ. Tìm kiếm và chi tiết phòng mỗi endpoint giới hạn 60 lần mỗi phút theo IP.

**BP-06 đã hiện thực ở backend:** gửi, xem, rút yêu cầu thuê; duyệt, từ chối và hủy duyệt yêu cầu thuê, chặn một người thuê giữ hai phòng cùng lúc (BR-28); lập, sửa, gửi, thu hồi và xem hợp đồng, người thuê đồng ý hoặc yêu cầu sửa; xác nhận nhận cọc, hủy hợp đồng chưa bắt đầu và ghi nhận hoàn cọc; sửa chỉ số điện nước lúc bàn giao; các tác vụ định kỳ mỗi giờ (hết hạn yêu cầu thuê, hủy hợp đồng quá hạn giữ chỗ, nhắc hạn giữ chỗ, đánh dấu hợp đồng sắp hết hạn).

**BP-07 đã hiện thực ở backend:** công thức của hóa đơn định kỳ — tiền phòng và phí dịch vụ tính theo tỷ lệ ngày ở với kỳ không trọn tháng (BR-15), tiền điện nước theo chỉ số và đơn giá đã chốt trong hợp đồng (BR-13, BR-14), tổng hóa đơn gồm dòng điều chỉnh và không được âm (FR-41), mọi khoản làm tròn đến đồng; xác định kỳ hóa đơn kế tiếp, quy tắc lập từ ngày 25 và không lập hóa đơn định kỳ cho tháng trả phòng trở đi (FR-91). Endpoint đã có: chỉ số cũ của kỳ kế tiếp của một hợp đồng (`GET /contracts/{contractId}/meter-readings/latest`) — chỉ số mới của hóa đơn chưa hủy gần nhất, hóa đơn thanh lý nếu có, hoặc chỉ số đầu của hợp đồng khi chưa có hóa đơn (BR-14); chốt chỉ số và lập hóa đơn định kỳ ở Nháp cho kỳ kế tiếp (`POST /contracts/{contractId}/invoices`) — kỳ, chỉ số cũ và mọi số tiền do server tính, chỉ nhận dòng điều chỉnh, chặn khi còn hóa đơn Nháp, khi đã có hóa đơn thanh lý hoặc khi kỳ thuộc tháng trả phòng (FR-38 tới FR-43, FR-91); phát hành hóa đơn Nháp (`POST /invoices/{id}/issue`) — hạn thanh toán tính từ ngày phát hành, tổng bằng 0 thì Đã thanh toán ngay; sửa và hủy hóa đơn định kỳ mới nhất chưa thu đồng nào (`PUT /invoices/{id}`, `POST /invoices/{id}/cancel`) — sửa hóa đơn đã phát hành thì hạn tính lại từ ngày sửa, có nhật ký và thông báo cho người thuê (FR-49, FR-50, FR-52); danh sách hóa đơn theo hợp đồng và của mọi hợp đồng theo vai trò, có lọc và phân trang (`GET /contracts/{contractId}/invoices`, `GET /invoices`, FR-103); chi tiết hóa đơn kèm cách tính và mã VietQR cho người thuê khi còn phải trả (`GET /invoices/{id}`, FR-44, FR-78). Người thuê không thấy hóa đơn chưa phát hành. Người thuê báo đã thanh toán kèm minh chứng (`POST /invoices/{id}/payment-reports`, 10 lần mỗi giờ) — hóa đơn sang Chờ xác nhận; chỉ Chủ trọ sở hữu xác nhận số tiền thực thu hoặc từ chối kèm lý do (`POST /invoices/{id}/payment-reports/{reportId}/confirm`, `/reject`) — hóa đơn sang Đã thanh toán, Thanh toán một phần hoặc Quá hạn theo số đã thu và hạn thanh toán, có nhật ký và thông báo (FR-45 tới FR-48, BR-06b); báo thanh toán và lập bảng thanh lý chạy cùng lúc trên một hóa đơn thì một bên nhận `409`. Tác vụ định kỳ mỗi giờ gắn cờ Quá hạn cho hóa đơn Chưa thanh toán hoặc Thanh toán một phần đã sang ngày sau hạn thanh toán (giờ Việt Nam), kể cả hóa đơn thanh lý còn nợ, và thông báo cho hai bên; chạy lại không nhắc trùng (FR-51, FR-96).

**BP-10 (phần 1) đã hiện thực ở backend:** một trong hai bên gửi thông báo trả phòng khi hợp đồng đã bắt đầu, hệ thống ghi bên gửi và cho biết có được tính phí phạt hay không (BR-22); bên đã gửi rút được thông báo khi chưa có hóa đơn thanh lý; chi tiết hợp đồng có thông báo trả phòng, hóa đơn thanh lý và thời điểm thanh lý.

**BP-10 (phần 2) đã hiện thực ở backend:** Chủ trọ lập và sửa hóa đơn thanh lý ở Nháp — kỳ cuối theo hai trường hợp của FR-93, tiền phòng và phí dịch vụ theo tỷ lệ ngày, điện nước lần cuối, hệ thống tự kết chuyển công nợ các hóa đơn còn nợ và thêm dòng trừ tiền cọc, phí phạt chỉ khi đủ điều kiện và không vượt cọc (BR-22); gửi bảng cho người thuê, người thuê đồng ý hoặc yêu cầu sửa kèm lý do, Chủ trọ tự chốt khi người thuê không phản hồi quá 7 ngày; bảng khóa theo dấu số dư; hoàn tất thanh lý kèm ghi nhận hoàn cọc khi số dư âm, kể cả khi số dư dương chưa trả đủ (FR-96), hợp đồng sang Đã thanh lý và phòng sang Trống hoặc Bảo trì. Chi tiết hóa đơn theo cấu trúc `GET /invoices/{id}` dùng chung với BP-07.

**Thông báo đã hiện thực ở backend:** người dùng xem thông báo của mình (lọc đã đọc hoặc chưa đọc, phân trang, mới nhất trước), đếm số thông báo chưa đọc, đánh dấu một thông báo hoặc tất cả là đã đọc.

**Nhật ký hệ thống đã hiện thực ở backend:** Admin tra cứu nhật ký, lọc theo đối tượng, người thực hiện, loại thao tác và khoảng thời gian, phân trang, mới nhất trước; nhật ký khai báo và sửa tài khoản nhận tiền chỉ hiện 4 chữ số cuối của số tài khoản (BR-26). Không có endpoint sửa hay xóa nhật ký.

**Dashboard Chủ trọ đã hiện thực ở backend:** số phòng theo trạng thái, số hóa đơn chưa thu và phần còn phải trả, doanh thu đã xác nhận của 6 tháng gần nhất gom theo tháng giờ Việt Nam, và việc cần xử lý — yêu cầu thuê chờ duyệt, lượt báo thanh toán chờ xác nhận, hợp đồng chờ nhận cọc, không đếm việc đã quá hạn.

**Dashboard Người thuê đã hiện thực ở backend:** danh sách hợp đồng chưa kết thúc, số hóa đơn chưa thu và phần còn phải trả, tổng tiền đã được Chủ trọ xác nhận thu (không tính tiền cọc), và việc cần xử lý — hợp đồng chờ mình xác nhận, bảng thanh lý chờ mình đồng ý, không đếm việc đã quá hạn giữ chỗ.

**Dashboard Admin đã hiện thực ở backend:** số tài khoản theo vai trò (tính cả tài khoản bị khóa), số khu trọ và số phòng chưa lưu trữ, số hồ sơ Chủ trọ chờ duyệt.

**Frontend:** khung Vite + React + TypeScript + Tailwind, lớp gọi API và nền shadcn/ui theo hệ thống giao diện; định tuyến theo vai trò với route bảo vệ và file trang khung cho mọi màn hình, bốn layout (menu theo vai trò, chuông thông báo, đăng xuất), xử lý phiên hết hạn khi gặp `401` và hiển thị lỗi API theo mã trạng thái; thành phần dùng chung `StatusBadge`, `MoneyText`, `CountdownText`, `ConfirmDialog`, `ApiErrorAlert`, `PageHeader`, `ImageUploader` cùng các hàm định dạng tiền, ngày và nhãn trạng thái trong `utils/` có unit test bằng Vitest. Màn hình chức năng đã có: tìm phòng và chi tiết phòng công khai (P1, P2), trang không tìm thấy (P3); đăng nhập, đăng ký, quên và đặt lại mật khẩu (A1–A4); tài khoản và thông báo (S1, S2); phía Người thuê — dashboard, đăng ký làm Chủ trọ, yêu cầu thuê, hợp đồng, hóa đơn kèm báo thanh toán, bảng thanh lý (T1–T6); phía Chủ trọ — dashboard, khu trọ, phòng, tài khoản nhận tiền, yêu cầu thuê, hợp đồng, chốt chỉ số và lập hóa đơn, hóa đơn kèm xác nhận thanh toán, thanh lý (L1–L9); phía Admin — dashboard, hồ sơ Chủ trọ, tài khoản, nhật ký (AD1–AD4). Mọi màn hình của Phase 1 đã có; các màn Phase 2 (T7–T9, L10) chưa làm.

Tài liệu thiết kế cho Phase 1 đã hoàn tất trong `docs/`: đặc tả yêu cầu chức năng, sơ đồ use case và bảng truy vết use case, kiến trúc phần mềm, thiết kế cơ sở dữ liệu, thiết kế API, thiết kế an toàn, danh sách màn hình và sơ đồ điều hướng, hệ thống giao diện, chiến lược kiểm thử; `schema.sql` và `openapi.yaml` sinh từ code. Sơ đồ tuần tự chưa được thực hiện.

---

## 14. Tài liệu

README này là bản tóm tắt phục vụ người đọc nhanh. Nguồn nghiệp vụ đầy đủ là tài liệu **System & Business Analysis — Hệ thống Quản lý và Cho thuê Phòng trọ **, bao gồm phân tích chi tiết 13 quy trình nghiệp vụ, 30 quy tắc nghiệp vụ, 9 vòng đời trạng thái, danh mục sự kiện thông báo và ranh giới quyền hạn của AI.

Tài liệu phân tích và thiết kế nằm ở repo riêng tư [do-an-1-docs](https://github.com/nvvinh-dev/do-an-1-docs) (cần được chủ repo cấp quyền), clone vào thư mục `docs/` của repo này; `.gitignore` của repo code bỏ qua thư mục đó:

```bash
git clone https://github.com/nvvinh-dev/do-an-1-docs.git docs
```

Danh sách tài liệu, thứ tự ưu tiên khi các tài liệu lệch nhau và cách đọc theo từng việc nằm ở `docs/README.md`.

Quy ước làm việc chung của nhóm cũng được giữ ngoài Git và trao đổi trực tiếp giữa hai thành viên.
