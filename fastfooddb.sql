/*
   FastFoodHub Database Dump
   Updated for Normalized RBAC, Master-Detail Orders, and PCI-DSS Compliance
*/

CREATE DATABASE IF NOT EXISTS `fastfooddb`;
USE `fastfooddb`;

SET FOREIGN_KEY_CHECKS = 0;

-- Table structure for table `users`
DROP TABLE IF EXISTS `users`;
CREATE TABLE `users` (
  `UserId` int NOT NULL AUTO_INCREMENT,
  `Name` varchar(50) DEFAULT NULL,
  `Username` varchar(50) DEFAULT NULL,
  `Mobile` varchar(50) DEFAULT NULL,
  `Email` varchar(50) DEFAULT NULL,
  `Address` varchar(100) DEFAULT NULL,
  `PostCode` varchar(20) DEFAULT NULL,
  `Password` varchar(100) DEFAULT NULL,
  `ImageUrl` text,
  `CreatedDate` datetime DEFAULT NULL,
  `IsVerified` tinyint(1) DEFAULT '0',
  `VerificationCode` varchar(6) DEFAULT NULL,
  `CodeExpiredAt` datetime DEFAULT NULL,
  `IsActive` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`UserId`),
  UNIQUE KEY `Username` (`Username`),
  UNIQUE KEY `Mobile` (`Mobile`),
  UNIQUE KEY `Email` (`Email`)
) ENGINE=InnoDB AUTO_INCREMENT=10 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `roles`
DROP TABLE IF EXISTS `roles`;
CREATE TABLE `roles` (
  `RoleId` int NOT NULL AUTO_INCREMENT,
  `RoleName` varchar(50) NOT NULL,
  PRIMARY KEY (`RoleId`),
  UNIQUE KEY `RoleName` (`RoleName`)
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `user_roles`
DROP TABLE IF EXISTS `user_roles`;
CREATE TABLE `user_roles` (
  `UserRoleId` int NOT NULL AUTO_INCREMENT,
  `UserId` int NOT NULL,
  `RoleId` int NOT NULL,
  PRIMARY KEY (`UserRoleId`),
  KEY `fk_user_roles_users` (`UserId`),
  KEY `fk_user_roles_roles` (`RoleId`),
  CONSTRAINT `fk_user_roles_roles` FOREIGN KEY (`RoleId`) REFERENCES `roles` (`RoleId`) ON DELETE CASCADE,
  CONSTRAINT `fk_user_roles_users` FOREIGN KEY (`UserId`) REFERENCES `users` (`UserId`) ON DELETE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `payment`
DROP TABLE IF EXISTS `payment`;
CREATE TABLE `payment` (
  `PaymentId` int NOT NULL AUTO_INCREMENT,
  `TransactionId` varchar(100) DEFAULT NULL,
  `PaymentStatus` varchar(50) DEFAULT NULL,
  `PaymentDate` datetime DEFAULT NULL,
  `PaymentMode` varchar(50) DEFAULT NULL,
  PRIMARY KEY (`PaymentId`)
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `orders`
DROP TABLE IF EXISTS `orders`;
CREATE TABLE `orders` (
  `OrderId` int NOT NULL AUTO_INCREMENT,
  `OrderNo` varchar(100) NOT NULL,
  `UserId` int DEFAULT NULL,
  `OrderDate` datetime DEFAULT NULL,
  `TotalAmount` decimal(10,2) DEFAULT NULL,
  `Status` varchar(50) DEFAULT NULL,
  `PaymentId` int DEFAULT NULL,
  `CouponId` int DEFAULT NULL,
  PRIMARY KEY (`OrderId`),
  UNIQUE KEY `OrderNo` (`OrderNo`),
  KEY `UserId` (`UserId`),
  KEY `fk_orders_payment` (`PaymentId`),
  KEY `fk_orders_coupons` (`CouponId`),
  CONSTRAINT `fk_orders_coupons` FOREIGN KEY (`CouponId`) REFERENCES `coupons` (`CouponId`) ON DELETE SET NULL,
  CONSTRAINT `fk_orders_payment` FOREIGN KEY (`PaymentId`) REFERENCES `payment` (`PaymentId`) ON DELETE SET NULL,
  CONSTRAINT `fk_orders_users` FOREIGN KEY (`UserId`) REFERENCES `users` (`UserId`) ON DELETE SET NULL
) ENGINE=InnoDB AUTO_INCREMENT=9 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `order_details`
DROP TABLE IF EXISTS `order_details`;
CREATE TABLE `order_details` (
  `OrderDetailId` int NOT NULL AUTO_INCREMENT,
  `OrderId` int NOT NULL,
  `ProductId` int NOT NULL,
  `Quantity` int NOT NULL,
  `UnitPrice` decimal(10,2) NOT NULL,
  PRIMARY KEY (`OrderDetailId`),
  KEY `fk_order_details_orders` (`OrderId`),
  KEY `fk_order_details_products` (`ProductId`),
  CONSTRAINT `fk_order_details_orders` FOREIGN KEY (`OrderId`) REFERENCES `orders` (`OrderId`) ON DELETE CASCADE,
  CONSTRAINT `fk_order_details_products` FOREIGN KEY (`ProductId`) REFERENCES `products` (`ProductId`) ON DELETE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=15 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `categories`
DROP TABLE IF EXISTS `categories`;
CREATE TABLE `categories` (
  `CategoryId` int NOT NULL AUTO_INCREMENT,
  `Name` varchar(50) DEFAULT NULL,
  `ImageUrl` text,
  `IsActive` tinyint(1) DEFAULT NULL,
  `CreatedDate` datetime DEFAULT NULL,
  PRIMARY KEY (`CategoryId`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `products`
DROP TABLE IF EXISTS `products`;
CREATE TABLE `products` (
  `ProductId` int NOT NULL AUTO_INCREMENT,
  `Name` varchar(50) DEFAULT NULL,
  `Description` text,
  `Price` decimal(10,2) DEFAULT NULL,
  `Quantity` int DEFAULT NULL,
  `ImageUrl` text,
  `CategoryId` int DEFAULT NULL,
  `IsActive` tinyint(1) DEFAULT NULL,
  `CreatedDate` datetime DEFAULT NULL,
  PRIMARY KEY (`ProductId`),
  KEY `CategoryId` (`CategoryId`),
  CONSTRAINT `products_ibfk_1` FOREIGN KEY (`CategoryId`) REFERENCES `categories` (`CategoryId`) ON DELETE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `reviews`
DROP TABLE IF EXISTS `reviews`;
CREATE TABLE `reviews` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ProductId` int NOT NULL,
  `UserId` int NOT NULL,
  `Rating` int NOT NULL,
  `Comment` text,
  `CreatedDate` datetime DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `fk_reviews_products` (`ProductId`),
  KEY `fk_reviews_users` (`UserId`),
  CONSTRAINT `fk_reviews_products` FOREIGN KEY (`ProductId`) REFERENCES `products` (`ProductId`) ON DELETE CASCADE,
  CONSTRAINT `fk_reviews_users` FOREIGN KEY (`UserId`) REFERENCES `users` (`UserId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `carts`
DROP TABLE IF EXISTS `carts`;
CREATE TABLE `carts` (
  `CartId` int NOT NULL AUTO_INCREMENT,
  `ProductId` int DEFAULT NULL,
  `Quantity` int DEFAULT NULL,
  `UserId` int DEFAULT NULL,
  `CouponId` int DEFAULT NULL,
  PRIMARY KEY (`CartId`),
  KEY `ProductId` (`ProductId`),
  KEY `UserId` (`UserId`),
  KEY `fk_carts_coupons` (`CouponId`),
  CONSTRAINT `carts_ibfk_1` FOREIGN KEY (`ProductId`) REFERENCES `products` (`ProductId`) ON DELETE CASCADE,
  CONSTRAINT `carts_ibfk_2` FOREIGN KEY (`UserId`) REFERENCES `users` (`UserId`) ON DELETE CASCADE,
  CONSTRAINT `fk_carts_coupons` FOREIGN KEY (`CouponId`) REFERENCES `coupons` (`CouponId`) ON DELETE SET NULL
) ENGINE=InnoDB AUTO_INCREMENT=9 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `coupons`
DROP TABLE IF EXISTS `coupons`;
CREATE TABLE `coupons` (
  `CouponId` int NOT NULL AUTO_INCREMENT,
  `Code` varchar(50) NOT NULL,
  `DiscountPercent` decimal(5,2) DEFAULT NULL,
  `ExpiryDate` datetime NOT NULL,
  `IsActive` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`CouponId`),
  UNIQUE KEY `UQ_coupons_Code` (`Code`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `contact`
DROP TABLE IF EXISTS `contact`;
CREATE TABLE `contact` (
  `ContactId` int NOT NULL AUTO_INCREMENT,
  `Name` varchar(50) DEFAULT NULL,
  `Email` varchar(50) DEFAULT NULL,
  `Subject` varchar(200) DEFAULT NULL,
  `Message` text,
  `CreateDate` datetime DEFAULT NULL,
  PRIMARY KEY (`ContactId`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `audit_logs`
DROP TABLE IF EXISTS `audit_logs`;
CREATE TABLE `audit_logs` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `UserId` int DEFAULT NULL,
  `Action` varchar(100) NOT NULL,
  `TableName` varchar(100) NOT NULL,
  `RecordId` int DEFAULT NULL,
  `Timestamp` datetime NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `fk_audit_logs_users` (`UserId`),
  CONSTRAINT `fk_audit_logs_users` FOREIGN KEY (`UserId`) REFERENCES `users` (`UserId`) ON DELETE SET NULL
) ENGINE=InnoDB AUTO_INCREMENT=9 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- --------------------------------------------------------
-- Dumping data
-- --------------------------------------------------------

-- Roles
INSERT INTO `roles` (`RoleId`, `RoleName`) VALUES (1, 'Admin');
INSERT INTO `roles` (`RoleId`, `RoleName`) VALUES (2, 'Customer');

-- Users
INSERT INTO `users` (`UserId`, `Name`, `Username`, `Mobile`, `Email`, `Address`, `PostCode`, `Password`, `ImageUrl`, `CreatedDate`, `IsVerified`, `IsActive`) VALUES (1, 'Administrator', 'admin', '0900000000', 'admin@fastfoodhub.com', 'System Admin', '000000', '$2a$11$y5N999ZmFMHM1Cn7H9Qy2.z4vf70NLka8Tv115HzvH4scNg30UF56', NULL, '2026-06-11 16:26:28', 1, 1);
INSERT INTO `users` (`UserId`, `Name`, `Username`, `Mobile`, `Email`, `Address`, `PostCode`, `Password`, `ImageUrl`, `CreatedDate`, `IsVerified`, `IsActive`) VALUES (2, 'long', 'long99', '02843774', 'anh.nguyen.cit20@eiu.edu.vn', 'Long An', '882872', '$2a$11$BqwF38576PnC0oIpKcHGOO1UdbIrFb4rQCp2norhcCWSP5JPieqm6', NULL, '2026-06-11 16:27:24', 1, 1);
INSERT INTO `users` (`UserId`, `Name`, `Username`, `Mobile`, `Email`, `Address`, `PostCode`, `Password`, `ImageUrl`, `CreatedDate`, `IsVerified`, `IsActive`) VALUES (9, 'Lê Long', 'longka', '0825788410', 'ndaanh001@gmail.com', 'hailong', '535251', '$2a$11$pC9HTYHVvuC.QF9Ml6TiReVYnJkdJb.ZcbEjakz9OMY38rdYh8voG', NULL, '2026-06-11 18:47:34', 1, 1);

-- User Roles
INSERT INTO `user_roles` (`UserRoleId`, `UserId`, `RoleId`) VALUES (1, 1, 1); -- admin -> Admin
INSERT INTO `user_roles` (`UserRoleId`, `UserId`, `RoleId`) VALUES (2, 2, 2); -- long99 -> Customer
INSERT INTO `user_roles` (`UserRoleId`, `UserId`, `RoleId`) VALUES (3, 9, 2); -- longka -> Customer

-- Categories
INSERT INTO `categories` (`CategoryId`, `Name`, `ImageUrl`, `IsActive`, `CreatedDate`) VALUES (1, 'Burger', '/Images/Category/burger.jpg', 1, '2026-05-28 23:03:27');
INSERT INTO `categories` (`CategoryId`, `Name`, `ImageUrl`, `IsActive`, `CreatedDate`) VALUES (2, 'Pizza', '/Images/Category/pizza.jpg', 1, '2026-05-28 23:03:27');
INSERT INTO `categories` (`CategoryId`, `Name`, `ImageUrl`, `IsActive`, `CreatedDate`) VALUES (3, 'Drink', '/images/products/97cd7052-0b56-4378-81a1-56b2476767dd.jpg', 1, '2026-06-11 19:16:19');

-- Products
INSERT INTO `products` (`ProductId`, `Name`, `Description`, `Price`, `Quantity`, `ImageUrl`, `CategoryId`, `IsActive`, `CreatedDate`) VALUES (1, 'Cheese Burger', 'Cheese Burger with fries', '120.00', 10, '/Images/Product/burger.jpg', 1, 1, '2026-05-28 23:03:27');
INSERT INTO `products` (`ProductId`, `Name`, `Description`, `Price`, `Quantity`, `ImageUrl`, `CategoryId`, `IsActive`, `CreatedDate`) VALUES (2, 'Cheese Pizza', 'Cheese Pizza Large Size', '200.00', 8, '/Images/Product/pizza.jpg', 2, 1, '2026-05-28 23:03:27');
INSERT INTO `products` (`ProductId`, `Name`, `Description`, `Price`, `Quantity`, `ImageUrl`, `CategoryId`, `IsActive`, `CreatedDate`) VALUES (3, 'Blue Water', 'Ngon', '25.00', 15, '/images/products/579b90a6-da08-4864-9374-ec0afc233a16.jpg', 3, 1, '2026-06-11 19:17:02');

-- Coupons
INSERT INTO `coupons` (`CouponId`, `Code`, `DiscountPercent`, `ExpiryDate`, `IsActive`) VALUES (1, 'ANH', '20.00', '2030-12-21 00:00:00', 1);

-- Contacts
INSERT INTO `contact` (`ContactId`, `Name`, `Email`, `Subject`, `Message`, `CreateDate`) VALUES (1, 'Lan', 'ndaanh001@gmail.com', 'Món ăn dỡ', 'quá dỡ', '2026-06-11 18:50:15');

-- Payments
INSERT INTO `payment` (`PaymentId`, `TransactionId`, `PaymentStatus`, `PaymentDate`, `PaymentMode`) VALUES (1, 'TXN-INIT-001', 'Success', '2026-06-12 11:47:22', 'COD');
INSERT INTO `payment` (`PaymentId`, `TransactionId`, `PaymentStatus`, `PaymentDate`, `PaymentMode`) VALUES (2, 'TXN-INIT-002', 'Pending', '2026-06-12 12:10:58', 'COD');

-- Orders
INSERT INTO `orders` (`OrderId`, `OrderNo`, `UserId`, `OrderDate`, `TotalAmount`, `Status`, `PaymentId`, `CouponId`) VALUES (1, 'ORD-FF819328547640A7', 9, '2026-06-12 11:47:22', '600.00', 'Completed', 1, NULL);
INSERT INTO `orders` (`OrderId`, `OrderNo`, `UserId`, `OrderDate`, `TotalAmount`, `Status`, `PaymentId`, `CouponId`) VALUES (2, 'ORD-7D240E07EF154A03', 9, '2026-06-12 12:10:58', '160.00', 'Processing', 2, NULL);

-- Order Details
INSERT INTO `order_details` (`OrderDetailId`, `OrderId`, `ProductId`, `Quantity`, `UnitPrice`) VALUES (1, 1, 2, 3, '200.00');
INSERT INTO `order_details` (`OrderDetailId`, `OrderId`, `ProductId`, `Quantity`, `UnitPrice`) VALUES (2, 2, 2, 1, '200.00');

SET FOREIGN_KEY_CHECKS = 1;