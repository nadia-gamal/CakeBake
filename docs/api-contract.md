# API Contract Snapshot

This snapshot records the HTTP behavior of the API. JSON property names below use the API's configured `System.Text.Json` camel-case policy. Validation-problem responses are `ValidationProblemDetails` with `type`, `title`, `status` (400), `errors` (field-to-message-array), and `traceId` fields, plus a top-level `message` containing the first validation error text. This applies to automatic `[ApiController]` responses and manual `ValidationProblem(ModelState)` responses. Request bodies are limited to 1 MiB by default (`RequestLimits:MaxJsonBodyBytes`); image-upload actions retain their 5 MiB endpoint limit.

Raw `Product` entity JSON contains `id`, `name`, `description`, `price`, `stockQuantity`, `imageUrl`, `isAvailable`, `categoryId`, `category`, `orderItems`, and `cartItems`. Raw `Category` entity JSON contains `id`, `name`, `imageUrl`, and `products`. These entity shapes apply where the tables below say product/category entities; nested navigation values are subject to the configured cycle suppression. DTO/view-model fields are listed at their endpoint.

## Authorization and rate limits

- `GET/POST/PUT/PATCH/DELETE` routes explicitly marked below as public have no controller-level authorization requirement.
- `[Authorize]` requires an authenticated user with a valid JWT security-stamp claim matching the current account. A missing/deleted user, changed security stamp (including after password reset/change, admin email change, or logout), active lockout, or unconfirmed email causes authentication to fail with 401 and an empty body. `[Authorize(Roles = "Admin")]` and `[Authorize(Roles = "Customer")]` additionally require the named role. Authenticated users missing a required role receive 403 with an empty body.
- Rate-limit policies are IP-partitioned fixed-window policies, queue limit 0, and return 429 with `{ "message": "Too many requests. Please try again later." }`. When the lease supplies a retry interval, the middleware sets `Retry-After` to its ceiling in whole seconds.
- Current configured limits: `auth-login` 10 requests/minute; `otp-send` 5 requests/10 minutes; `otp-verify` 10 requests/10 minutes; `contact` 5 requests/10 minutes.
- Login's identity lockout is separate from the rate limiter: it returns 429 with `{ "message": "Too many failed attempts. Please try again in 15 minutes." }` and a `Retry-After` header of the remaining lockout seconds rounded up (minimum 1; fallback 900).

## Validation rules

- Authentication request emails are required, valid email addresses, and at most 256 characters. Password and new-password fields are required, 6-128 characters; confirmation passwords are required and at most 128 characters. Registration full names are required and at most 100 characters.
- OTPs are required and exactly six ASCII digits.
- Cart request `productId` values must be positive. Quantity and change checks remain as described in the cart endpoint table.
- Checkout delivery addresses are required and at most 250 characters; phone numbers are required and at most 40 characters before normalization; notes are optional and at most 500 characters.
- Contact name (required, 100), email (required, valid email, 256), phone (optional, 30), subject (required, 150), and message (required, 2000) are length-limited in characters.
- Category names are required and 2-100 characters. Product names are required and 2-150 characters; descriptions are required and 10-1000 characters. Profile full names are required and at most 100 characters, and profile emails are required, valid email addresses, and at most 256 characters. Optional profile current/new/confirmation password fields are at most 128 characters; new passwords retain the six-character minimum.

## Endpoints

### Authentication — `/api/auth`

| Verb + route | Authorization / policy | Outcome | Status | Body / headers |
|---|---|---|---:|---|
| `POST /api/auth/register` | Public; `otp-send` | Invalid full name/email or mismatched passwords | 400 | `{ "message": "Please provide valid registration details and matching passwords." }` |
| | | Existing verified email | 409 | `{ "message": "This email is already registered." }` |
| | | Identity creation failure | 400 | `{ "message": "Registration failed.", "errors": [identity descriptions] }` |
| | | Existing unverified email (OTP sent or cooldown skipped) | 200 | `{ "message": "A new verification code has been sent." }` |
| | | Account created | 200 | `{ "message": "Account created. Please verify your email using the code we sent." }` |
| | | IP rate limit exceeded | 429 | Rate-limit body and optional `Retry-After` as specified above |
| `POST /api/auth/login` | Public; `auth-login` | Unknown email / bad password | 401 | `{ "message": "Invalid email or password." }` |
| | | Identity lockout | 429 | `{ "message": "Too many failed attempts. Please try again in 15 minutes." }`; `Retry-After` in whole seconds |
| | | Email not verified | 401 | `{ "message": "Please verify your email before signing in." }` |
| | | Success | 200 | `{ "accessToken": string, "expiresAt": date-time, "email": string, "fullName": string, "roles": string[] }`; expiration is 14 days with `rememberMe`, otherwise 8 hours |
| | | IP rate limit exceeded | 429 | Rate-limit body and optional `Retry-After` |
| `GET /api/auth/me` | Authenticated | User lookup fails | 404 | Empty body |
| | | Success | 200 | `{ "id": string, "email": string, "fullName": string, "imageUrl": string|null, "roles": string[] }` |
| `POST /api/auth/logout` | Authenticated | Success | 200 | `{ "message": "Signed out. Remove the access token from the client." }` |
| `POST /api/auth/verify-otp` | Public; `otp-verify` | Email not found | 404 | `{ "message": "User not found." }` |
| | | OTP attempt lock | 429 | `{ "message": "Too many failed attempts. Please try again in 15 minutes." }` |
| | | OTP invalid or expired | 400 | `{ "message": "Invalid or expired verification code." }` |
| | | Success | 200 | `{ "message": "Email verified successfully. You can now sign in." }` |
| | | IP rate limit exceeded | 429 | Rate-limit body and optional `Retry-After` |
| `POST /api/auth/resend-otp` | Public; `otp-send` | Unknown email (anti-enumeration) | 200 | `{ "message": "If the account exists, a new code has been sent." }` |
| | | Existing email (OTP sent or cooldown skipped) | 200 | `{ "message": "A new verification code has been sent." }` |
| | | IP rate limit exceeded | 429 | Rate-limit body and optional `Retry-After` |
| `POST /api/auth/forgot-password` | Public; `otp-send` | Any email (anti-enumeration; cooldown may skip email) | 200 | `{ "message": "If an account exists for this email, password reset instructions have been sent." }` |
| | | IP rate limit exceeded | 429 | Rate-limit body and optional `Retry-After` |
| `POST /api/auth/reset-password` | Public; `otp-verify` | Mismatched passwords | 400 | `{ "message": "Passwords do not match." }` |
| | | Unknown email | 400 | `{ "message": "Invalid reset request." }` |
| | | OTP attempt lock | 429 | `{ "message": "Too many failed attempts. Please try again in 15 minutes." }` |
| | | OTP invalid or expired | 400 | `{ "message": "Invalid or expired verification code." }` |
| | | Identity reset failure | 400 | `{ "message": "Password reset failed.", "errors": [identity descriptions] }` |
| | | Success | 200 | `{ "message": "Password has been reset successfully." }` |
| | | IP rate limit exceeded | 429 | Rate-limit body and optional `Retry-After` |

### Administrator — `/api/admin` (all routes require role `Admin`)

| Verb + route | Outcome | Status | Body |
|---|---|---:|---|
| `GET /api/admin/dashboard` | Success | 200 | `{ "productsCount": number, "categoriesCount": number, "ordersCount": number, "usersCount": number, "outOfStockCount": number, "pendingOrders": number }` |
| `GET /api/admin/customers` | Success | 200 | Array of `{ "id": string, "fullName": string, "email": string, "imageUrl": string|null, "ordersCount": number }` |
| `GET /api/admin/notifications` | Success | 200 | Array (newest 20 orders) of `{ "orderId": number, "customerName": string, "status": string, "orderDate": date-time }` |
| `GET /api/admin/contact-messages?page=1&pageSize=20` | Success | 200 | `{ "items": [{ "id": number, "name": string, "email": string, "phone": string|null, "subject": string, "message": string, "sentAt": date-time }], "totalCount": number, "page": number, "pageSize": number }`; newest messages first; `pageSize` is clamped to 1-50 and `page` to at least 1 |
| `DELETE /api/admin/contact-messages/{id}` | Message not found | 404 | `{ "message": "Contact message not found." }` |
| | Success | 204 | Empty body |
| `GET /api/admin/settings` | User profile not found | 404 | Empty body |
| | Success | 200 | Profile settings object: `{ "fullName": string, "email": string, "currentImage": string|null }` |
| `PUT /api/admin/settings` | Invalid model state | 400 | Validation-problem JSON with field errors |
| | Image upload failure | 502 | `{ "message": "Image upload failed. Please try again." }` |
| | Update succeeded | 200 | `{ "message": "Profile updated successfully." }` |
| | Email changed without a current password | 400 | `{ "message": "Current password is required to change your email." }` |
| Email changed with an incorrect current password | 400 | `{ "message": "Current password is incorrect." }` |
| Other update failure | 400 | `{ "message": "Unable to update profile." }` |

### Orders — `/api/orders`

| Verb + route | Authorization | Outcome | Status | Body |
|---|---|---|---:|---|
| `GET /api/orders/checkout` | Authenticated | Success | 200 | Checkout object: `{ "items": [cart item objects], "grandTotal": number, "deliveryAddress": string, "phoneNumber": string, "notes": string|null }`; each cart item has `productId`, `productName`, `imageUrl`, `unitPrice`, `quantity`, `totalPrice`, `stockQuantity`, `isAvailable`, `hasStockIssue` |
| `POST /api/orders` | Authenticated | Missing/blank delivery address | 400 | `{ "message": "Delivery address and a valid phone number are required." }` |
| | | Invalid phone number | 400 | `{ "message": "Please enter a valid phone number." }` |
| | | Cart empty or stock no longer sufficient | 409 | `{ "message": "We couldn't place your order. Your cart may be empty, or some items are out of stock." }` |
| | | Success | 200 | `{ "message": "Your order has been placed successfully." }` |
| `GET /api/orders/mine` | Authenticated | Success | 200 | Array of orders `{ "id", "orderDate", "totalPrice", "status", "deliveryAddress", "phoneNumber", "notes", "items" }`; each item `{ "productName", "imageUrl", "quantity", "unitPrice", "total" }` |
| `GET /api/orders` | Role `Admin` | Success | 200 | Array of `{ "orderId": number, "customerName": string, "status": string, "orderDate": date-time, "totalPrice": number }` |
| `GET /api/orders/{id}` | Role `Admin` | Not found | 404 | Empty body |
| | Success | 200 | `{ "id", "orderDate", "status", "totalPrice", "deliveryAddress", "phoneNumber", "notes", "customerName", "customerEmail", "allowedNextStatuses", "items" }`; each item `{ "productId", "productName", "imageUrl", "quantity", "unitPrice" }`; enum values are JSON strings |
| `PATCH /api/orders/{id}/status` | Role `Admin` | Undefined order status value | 400 | `{ "message": "Invalid order status." }` |
| | | Order not found | 404 | `{ "message": "Order not found." }` |
| | | Disallowed transition | 409 | `{ "message": "This status change is not allowed." }` |
| | | Concurrent modification | 409 | `{ "message": "The order was modified by someone else. Please reload and try again." }` |
| | | Success | 200 | `{ "message": "Order status updated successfully.", "status": string }` |

### Cart — `/api/cart` (all routes require authentication)

| Verb + route | Outcome | Status | Body |
|---|---|---:|---|
| `GET /api/cart` | Success | 200 | Cart object `{ "items": [cart item objects], "grandTotal": number, "totalItems": number }`; item fields: `productId`, `productName`, `imageUrl`, `unitPrice`, `quantity`, `totalPrice`, `stockQuantity`, `isAvailable`, `hasStockIssue` |
| `GET /api/cart/count` | Success | 200 | `{ "count": number }` |
| `POST /api/cart/items` | Quantity outside 1..1000 | 400 | `{ "message": "Invalid quantity." }` |
| | Product unavailable | 404 | `{ "message": "This product is not available." }` |
| | Out of stock | 409 | `{ "message": "This product is out of stock." }` |
| | Added | 200 | `{ "message": "Product added to cart.", "cart": cart object, "count": number }` |
| | Quantity adjusted to stock | 200 | `{ "message": "Only {availableStock} available. Quantity adjusted.", "cart": cart object, "count": number }` |
| `PUT /api/cart/items` | Quantity outside 0..1000 | 400 | `{ "message": "Invalid quantity." }` |
| | Item absent | 404 | `{ "message": "Item not found in cart." }` |
| | Updated, adjusted to stock, or removed | 200 | Cart object |
| `PATCH /api/cart/items/quantity` | Change is zero or absolute change exceeds 1000 | 400 | `{ "message": "Invalid quantity." }` |
| | Success (missing item yields quantity 0) | 200 | `{ "quantity": number, "count": number, "cart": cart object }` |
| `DELETE /api/cart/items/{productId}` | Success (including absent item) | 200 | Cart object |

### Storefront — `/api/store` (public)

| Verb + route | Outcome | Status | Body |
|---|---|---:|---|
| `GET /api/store/home` | Success | 200 | `{ "featuredProducts": [up to 3 product view models], "bestSellers": [], "newArrivals": [up to 6 product entities], "categories": [category entities] }`. Product view model fields: `id`, `name`, `price`, `imageUrl`, `categoryName`, `cartQuantity`, `isAvailable`, `stockQuantity`. `cartQuantity` reflects the authenticated user's cart, otherwise 0. |
| `GET /api/store/shop` | Success | 200 | `{ "categories": [category entities], "products": [product view models], "currentPage": number, "totalPages": number, "totalCount": number, "search": string|null, "categoryId": number|null }`; page is clamped to at least 1, page size is 6 |
| `GET /api/store/about` | Success | 200 | `{ "brand": "CakeBake", "title": "A little sweetness in every moment", "description": "Freshly baked treats made with care.", "image": "/assets/img/AboutBanner.jpg" }` |

### Products — `/api/products`

| Verb + route | Authorization | Outcome | Status | Body |
|---|---|---|---:|---|
| `GET /api/products` | Public | Success | 200 | Array of product entities; optional `categoryId` and `isAvailable` filters |
| `GET /api/products/paged` | Public | Success | 200 | `{ "items": [product entities], "totalCount": number, "page": number, "pageSize": number, "totalPages": number }`; page and page size are clamped |
| `GET /api/products/{id}` | Public | Not found | 404 | Empty body |
| | | Success | 200 | `{ "product": product entity, "relatedProducts": [product entities], "cartQuantity": number }`; cart quantity is 0 for unauthenticated callers |
| `POST /api/products` | Role `Admin`; multipart form | Invalid model state | 400 | Validation-problem JSON with field errors |
| | | Duplicate name | 409 | `{ "message": "A product with this name already exists." }` |
| | | Image upload failure | 502 | `{ "message": "Image upload failed. Please try again." }` |
| | | Success | 200 | `{ "message": "Product created successfully." }` |
| `PUT /api/products/{id}` | Role `Admin`; multipart form | Route/form ID mismatch | 400 | Empty body |
| | | Invalid model state | 400 | Validation-problem JSON with field errors |
| | | Missing product or duplicate name | 409 | `{ "message": "Product could not be updated. Check whether its name is already used." }` |
| | | Image upload failure | 502 | `{ "message": "Image upload failed. Please try again." }` |
| | | Success | 200 | `{ "message": "Product updated successfully." }` |
| `DELETE /api/products/{id}` | Role `Admin` | Linked order history prevents deletion | 409 | `{ "message": "This product is linked to existing order history and cannot be deleted." }` |
| | | Success (including absent product) | 204 | Empty body |

### Categories — `/api/categories`

| Verb + route | Authorization | Outcome | Status | Body |
|---|---|---|---:|---|
| `GET /api/categories` | Public | Success | 200 | Array of category entities |
| `GET /api/categories/{id}` | Public | Not found | 404 | Empty body |
| | | Success | 200 | Category entity |
| `POST /api/categories` | Role `Admin` | Invalid model state | 400 | Validation-problem JSON with field errors |
| | | Duplicate name | 409 | `{ "message": "Category already exists." }` |
| | | Success | 200 | `{ "message": "Category created successfully." }` |
| `PUT /api/categories/{id}` | Role `Admin` | Route/form ID mismatch | 400 | Empty body |
| | | Invalid model state | 400 | Validation-problem JSON with field errors |
| | | Missing category or duplicate name | 409 | `{ "message": "Category already exists." }` |
| | | Success | 200 | `{ "message": "Category updated successfully." }` |
| `DELETE /api/categories/{id}` | Role `Admin` | Missing category or category contains products | 409 | `{ "message": "Cannot delete a category that contains products." }` |
| | | Success | 204 | Empty body |

### Profile — `/api/profile` (all routes require role `Customer`)

| Verb + route | Outcome | Status | Body |
|---|---|---:|---|
| `GET /api/profile` | User not found | 404 | Empty body |
| | Success | 200 | `{ "fullName": string, "email": string, "currentImage": string|null }` |
| `PUT /api/profile` | Invalid model state | 400 | Validation-problem JSON with field errors; submitted `email` is read-only and does not change the account email |
| | Image upload failure | 502 | `{ "message": "Image upload failed. Please try again." }` |
| | Identity/profile update failed | 400 | `{ "message": "Profile update failed.", "errors": [identity error descriptions] }` |
| | Success | 200 | `{ "message": "Profile updated successfully." }` |

### Contact — `/api/contact`

| Verb + route | Authorization / policy | Outcome | Status | Body |
|---|---|---|---:|---|
| `POST /api/contact` | Public; `contact` | Invalid model state | 400 | Validation-problem JSON with field errors and top-level `message` |
| | | Success | 200 | `{ "message": "Your message has been sent successfully." }` |
| | | IP rate limit exceeded | 429 | Rate-limit body and optional `Retry-After` |
