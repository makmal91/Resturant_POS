/*
  Payments entered with a picked date were stored as 23:59:59.9999999 of that date.
  Days are now counted in Pakistan time (UTC+5), where that moment falls on the next day.
  This moves them to the last moment of the picked day in Pakistan time. Safe to run twice.
  Back up the database first.
*/
BEGIN TRANSACTION;

UPDATE InvoicePayments
SET PaymentDate = DATEADD(hour, -5, PaymentDate)
WHERE CAST(PaymentDate AS time(7)) = '23:59:59.9999999';
PRINT CONCAT('Payments moved: ', @@ROWCOUNT);

UPDATE Transactions
SET [Date] = DATEADD(hour, -5, [Date])
WHERE CAST([Date] AS time(7)) = '23:59:59.9999999';
PRINT CONCAT('Ledger lines moved: ', @@ROWCOUNT);

-- Sale journals made between midnight and 5 am carry the UTC date, one day before the sale's day.
UPDATE t
SET [Date] = CAST(DATEADD(hour, 5, s.SaleDate) AS date)
FROM Transactions t
JOIN SaleInvoices s ON s.Id = t.ReferenceId
WHERE t.TransactionType = 1
  AND t.[Date] = CAST(s.SaleDate AS date)
  AND CAST(DATEADD(hour, 5, s.SaleDate) AS date) > CAST(s.SaleDate AS date);
PRINT CONCAT('Sale journal lines moved: ', @@ROWCOUNT);

COMMIT TRANSACTION;
