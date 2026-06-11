/*
   FastFoodHub Database Dump
   Generated automatically on 2026-06-11
*/

CREATE DATABASE IF NOT EXISTS `fastfooddb`;
USE `fastfooddb`;

SET FOREIGN_KEY_CHECKS = 0;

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

-- Table structure for table `orders`
DROP TABLE IF EXISTS `orders`;
CREATE TABLE `orders` (
  `OrderDetailsId` int NOT NULL AUTO_INCREMENT,
  `OrderNo` varchar(100) DEFAULT NULL,
  `ProductId` int DEFAULT NULL,
  `Quantity` int DEFAULT NULL,
  `UserId` int DEFAULT NULL,
  `Status` varchar(50) DEFAULT NULL,
  `PaymentId` int DEFAULT NULL,
  `OrderDate` datetime DEFAULT NULL,
  `CouponId` int DEFAULT NULL,
  PRIMARY KEY (`OrderDetailsId`),
  UNIQUE KEY `OrderNo` (`OrderNo`),
  KEY `ProductId` (`ProductId`),
  KEY `UserId` (`UserId`),
  KEY `fk_orders_coupons` (`CouponId`),
  CONSTRAINT `fk_orders_coupons` FOREIGN KEY (`CouponId`) REFERENCES `coupons` (`CouponId`) ON DELETE SET NULL,
  CONSTRAINT `orders_ibfk_1` FOREIGN KEY (`ProductId`) REFERENCES `products` (`ProductId`),
  CONSTRAINT `orders_ibfk_2` FOREIGN KEY (`UserId`) REFERENCES `users` (`UserId`)
) ENGINE=InnoDB AUTO_INCREMENT=9 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Table structure for table `payment`
DROP TABLE IF EXISTS `payment`;
CREATE TABLE `payment` (
  `PaymentId` int NOT NULL AUTO_INCREMENT,
  `Name` varchar(50) DEFAULT NULL,
  `CardNo` varchar(50) DEFAULT NULL,
  `ExpiryDate` varchar(50) DEFAULT NULL,
  `CvvNo` int DEFAULT NULL,
  `Address` text,
  `PaymentMode` varchar(50) DEFAULT NULL,
  PRIMARY KEY (`PaymentId`)
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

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
  `Role` varchar(20) DEFAULT 'user',
  `IsVerified` tinyint(1) DEFAULT '0',
  `VerificationCode` varchar(6) DEFAULT NULL,
  `CodeExpiredAt` datetime DEFAULT NULL,
  PRIMARY KEY (`UserId`),
  UNIQUE KEY `Username` (`Username`),
  UNIQUE KEY `Mobile` (`Mobile`),
  UNIQUE KEY `Email` (`Email`)
) ENGINE=InnoDB AUTO_INCREMENT=10 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Dumping data for table `audit_logs`
INSERT INTO `audit_logs` (`Id`, `UserId`, `Action`, `TableName`, `RecordId`, `Timestamp`) VALUES (1, 2, 'Checkout', 'orders', 3, '2026-06-11 18:37:37');
INSERT INTO `audit_logs` (`Id`, `UserId`, `Action`, `TableName`, `RecordId`, `Timestamp`) VALUES (2, 2, 'Checkout', 'orders', 4, '2026-06-11 18:37:37');
INSERT INTO `audit_logs` (`Id`, `UserId`, `Action`, `TableName`, `RecordId`, `Timestamp`) VALUES (3, 9, 'Checkout', 'orders', 5, '2026-06-11 18:48:48');
INSERT INTO `audit_logs` (`Id`, `UserId`, `Action`, `TableName`, `RecordId`, `Timestamp`) VALUES (4, 9, 'Checkout', 'orders', 6, '2026-06-11 18:48:48');
INSERT INTO `audit_logs` (`Id`, `UserId`, `Action`, `TableName`, `RecordId`, `Timestamp`) VALUES (5, 1, 'Create', 'products', 3, '2026-06-11 19:17:02');
INSERT INTO `audit_logs` (`Id`, `UserId`, `Action`, `TableName`, `RecordId`, `Timestamp`) VALUES (6, 1, 'Create', 'products', 4, '2026-06-11 19:22:19');
INSERT INTO `audit_logs` (`Id`, `UserId`, `Action`, `TableName`, `RecordId`, `Timestamp`) VALUES (7, 9, 'Checkout', 'orders', 7, '2026-06-11 20:15:30');
INSERT INTO `audit_logs` (`Id`, `UserId`, `Action`, `TableName`, `RecordId`, `Timestamp`) VALUES (8, 9, 'Checkout', 'orders', 8, '2026-06-11 20:15:30');

-- Dumping data for table `carts`
INSERT INTO `carts` (`CartId`, `ProductId`, `Quantity`, `UserId`, `CouponId`) VALUES (2, 1, 1, 5, NULL);

-- Dumping data for table `categories`
INSERT INTO `categories` (`CategoryId`, `Name`, `ImageUrl`, `IsActive`, `CreatedDate`) VALUES (1, 'Burger', '/Images/Category/burger.jpg', 1, '2026-05-28 23:03:27');
INSERT INTO `categories` (`CategoryId`, `Name`, `ImageUrl`, `IsActive`, `CreatedDate`) VALUES (2, 'Pizza', '/Images/Category/pizza.jpg', 1, '2026-05-28 23:03:27');
INSERT INTO `categories` (`CategoryId`, `Name`, `ImageUrl`, `IsActive`, `CreatedDate`) VALUES (3, 'Drink', '/images/products/97cd7052-0b56-4378-81a1-56b2476767dd.jpg', 1, '2026-06-11 19:16:19');

-- Dumping data for table `contact`
INSERT INTO `contact` (`ContactId`, `Name`, `Email`, `Subject`, `Message`, `CreateDate`) VALUES (1, 'Lan', 'ndaanh001@gmail.com', 'Món ăn dỡ', 'quá dỡ', '2026-06-11 18:50:15');

-- Dumping data for table `coupons`
INSERT INTO `coupons` (`CouponId`, `Code`, `DiscountPercent`, `ExpiryDate`, `IsActive`) VALUES (1, 'ANH', '20.00', '2030-12-21 00:00:00', 1);

-- Dumping data for table `orders`
INSERT INTO `orders` (`OrderDetailsId`, `OrderNo`, `ProductId`, `Quantity`, `UserId`, `Status`, `PaymentId`, `OrderDate`, `CouponId`) VALUES (1, 'OD001', 1, 2, 2, 'Completed', 1, '2026-06-11 08:20:38', NULL);
INSERT INTO `orders` (`OrderDetailsId`, `OrderNo`, `ProductId`, `Quantity`, `UserId`, `Status`, `PaymentId`, `OrderDate`, `CouponId`) VALUES (2, 'OD002', 2, 1, 2, 'Completed', 1, '2026-06-11 08:20:38', NULL);
INSERT INTO `orders` (`OrderDetailsId`, `OrderNo`, `ProductId`, `Quantity`, `UserId`, `Status`, `PaymentId`, `OrderDate`, `CouponId`) VALUES (3, 'ORD-C492146732CE49CA', 2, 2, 2, 'Cancelled', 2, '2026-06-11 18:37:37', NULL);
INSERT INTO `orders` (`OrderDetailsId`, `OrderNo`, `ProductId`, `Quantity`, `UserId`, `Status`, `PaymentId`, `OrderDate`, `CouponId`) VALUES (4, 'ORD-D775E904685E4718', 1, 3, 2, 'Cancelled', 2, '2026-06-11 18:37:37', NULL);
INSERT INTO `orders` (`OrderDetailsId`, `OrderNo`, `ProductId`, `Quantity`, `UserId`, `Status`, `PaymentId`, `OrderDate`, `CouponId`) VALUES (5, 'ORD-7B01F953AA174EEC', 1, 7, 9, 'Processing', 3, '2026-06-11 18:48:48', NULL);
INSERT INTO `orders` (`OrderDetailsId`, `OrderNo`, `ProductId`, `Quantity`, `UserId`, `Status`, `PaymentId`, `OrderDate`, `CouponId`) VALUES (6, 'ORD-2A3DED08BA894C8F', 2, 10, 9, 'Pending', 3, '2026-06-11 18:48:48', NULL);
INSERT INTO `orders` (`OrderDetailsId`, `OrderNo`, `ProductId`, `Quantity`, `UserId`, `Status`, `PaymentId`, `OrderDate`, `CouponId`) VALUES (7, 'ORD-615F601EDB524B5B', 3, 12, 9, 'Pending', 4, '2026-06-11 20:15:30', 1);
INSERT INTO `orders` (`OrderDetailsId`, `OrderNo`, `ProductId`, `Quantity`, `UserId`, `Status`, `PaymentId`, `OrderDate`, `CouponId`) VALUES (8, 'ORD-0207D856304C4BD9', 4, 23, 9, 'Pending', 4, '2026-06-11 20:15:30', 1);

-- Dumping data for table `payment`
INSERT INTO `payment` (`PaymentId`, `Name`, `CardNo`, `ExpiryDate`, `CvvNo`, `Address`, `PaymentMode`) VALUES (1, 'Nguyen Van A', '123456789', '12/29', 123, 'Binh Duong', 'COD');
INSERT INTO `payment` (`PaymentId`, `Name`, `CardNo`, `ExpiryDate`, `CvvNo`, `Address`, `PaymentMode`) VALUES (2, 'long', NULL, NULL, NULL, 'Long An', 'COD');
INSERT INTO `payment` (`PaymentId`, `Name`, `CardNo`, `ExpiryDate`, `CvvNo`, `Address`, `PaymentMode`) VALUES (3, 'Lê Long', NULL, NULL, NULL, 'hailong', 'COD');
INSERT INTO `payment` (`PaymentId`, `Name`, `CardNo`, `ExpiryDate`, `CvvNo`, `Address`, `PaymentMode`) VALUES (4, 'Lê Long', NULL, NULL, NULL, 'hailong', 'COD');

-- Dumping data for table `products`
INSERT INTO `products` (`ProductId`, `Name`, `Description`, `Price`, `Quantity`, `ImageUrl`, `CategoryId`, `IsActive`, `CreatedDate`) VALUES (1, 'Cheese Burger', 'Cheese Burger with fries', '120.00', 0, '/Images/Product/burger.jpg', 1, 1, '2026-05-28 23:03:27');
INSERT INTO `products` (`ProductId`, `Name`, `Description`, `Price`, `Quantity`, `ImageUrl`, `CategoryId`, `IsActive`, `CreatedDate`) VALUES (2, 'Cheese Pizza', 'Cheese Pizza Large Size', '200.00', 8, '/Images/Product/pizza.jpg', 2, 1, '2026-05-28 23:03:27');
INSERT INTO `products` (`ProductId`, `Name`, `Description`, `Price`, `Quantity`, `ImageUrl`, `CategoryId`, `IsActive`, `CreatedDate`) VALUES (3, 'Blue Water', 'Ngon', '25.00', 0, '/images/products/579b90a6-da08-4864-9374-ec0afc233a16.jpg', 3, 1, '2026-06-11 19:17:02');
INSERT INTO `products` (`ProductId`, `Name`, `Description`, `Price`, `Quantity`, `ImageUrl`, `CategoryId`, `IsActive`, `CreatedDate`) VALUES (4, 'Buger', 'dssdsds', '200.00', 0, '', 1, 1, '2026-06-11 19:22:19');

-- Dumping data for table `reviews`
-- (No data in table `reviews`)

-- Dumping data for table `users`
INSERT INTO `users` (`UserId`, `Name`, `Username`, `Mobile`, `Email`, `Address`, `PostCode`, `Password`, `ImageUrl`, `CreatedDate`, `Role`, `IsVerified`, `VerificationCode`, `CodeExpiredAt`) VALUES (1, 'Administrator', 'admin', '0900000000', 'admin@fastfoodhub.com', 'System Admin', '000000', '$2a$11$y5N999ZmFMHM1Cn7H9Qy2.z4vf70NLka8Tv115HzvH4scNg30UF56', NULL, '2026-06-11 16:26:28', 'Admin', 1, NULL, NULL);
INSERT INTO `users` (`UserId`, `Name`, `Username`, `Mobile`, `Email`, `Address`, `PostCode`, `Password`, `ImageUrl`, `CreatedDate`, `Role`, `IsVerified`, `VerificationCode`, `CodeExpiredAt`) VALUES (2, 'long', 'long99', '02843774', 'anh.nguyen.cit20@eiu.edu.vn', 'Long An', '882872', '$2a$11$BqwF38576PnC0oIpKcHGOO1UdbIrFb4rQCp2norhcCWSP5JPieqm6', NULL, '2026-06-11 16:27:24', 'Customer', 1, NULL, NULL);
INSERT INTO `users` (`UserId`, `Name`, `Username`, `Mobile`, `Email`, `Address`, `PostCode`, `Password`, `ImageUrl`, `CreatedDate`, `Role`, `IsVerified`, `VerificationCode`, `CodeExpiredAt`) VALUES (9, 'Lê Long', 'longka', '0825788410', 'ndaanh001@gmail.com', 'hailong', '535251', '$2a$11$pC9HTYHVvuC.QF9Ml6TiReVYnJkdJb.ZcbEjakz9OMY38rdYh8voG', NULL, '2026-06-11 18:47:34', 'Customer', 1, NULL, NULL);

SET FOREIGN_KEY_CHECKS = 1;