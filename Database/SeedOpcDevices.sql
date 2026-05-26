-- Seed script for opc.opc_devices
-- Run this script to populate or update the device types and status tags

-- 1. Seed opc_devices
MERGE opc.opc_devices AS target
USING (VALUES
    ('APP-LIFT-CV', N'PLC Main Shuttle Rack (LIFT-CV)', NULL, 'LiftCV'),
    ('APP-SHU01', N'PLC Shuttle No.1', NULL, 'Shuttle'),
    ('APP-SHU02', N'PLC Shuttle No.2', NULL, 'Shuttle')
) AS source (device_name, display_name, ip_address, device_type)
ON (target.device_name = source.device_name)
WHEN MATCHED THEN
    UPDATE SET display_name = source.display_name,
               ip_address = COALESCE(source.ip_address, target.ip_address),
               device_type = source.device_type
WHEN NOT MATCHED THEN
    INSERT (device_name, display_name, ip_address, is_online, device_type)
    VALUES (source.device_name, source.display_name, source.ip_address, 0, source.device_type);
GO

-- 2. Seed initial tag mappings for Shuttle (based on the typical 22 tags/properties needed)
-- Example: Station mapping, Command code mapping, and handshake/control tags.
MERGE opc.opc_tag_mappings AS target
USING (VALUES
    ('Shuttle', 'Location1-1', '.Wcs.Location1_1', 'Int32'),
    ('Shuttle', 'Location1-2', '.Wcs.Location1_2', 'Int32'),
    ('Shuttle', 'Location1-3', '.Wcs.Location1_3', 'Int32'),
    ('Shuttle', 'Location1-4', '.Wcs.Location1_4', 'Int32'),
    ('Shuttle', 'Location1-5', '.Wcs.Location1_5', 'Int32'),
    ('Shuttle', 'Location2-1', '.Wcs.Location2_1', 'Int32'),
    ('Shuttle', 'Location2-2', '.Wcs.Location2_2', 'Int32'),
    ('Shuttle', 'Location2-3', '.Wcs.Location2_3', 'Int32'),
    ('Shuttle', 'Location2-4', '.Wcs.Location2_4', 'Int32'),
    ('Shuttle', 'Location2-5', '.Wcs.Location2_5', 'Int32'),
    ('Shuttle', 'Location3-1', '.Wcs.Location3_1', 'Int32'),
    ('Shuttle', 'Location3-2', '.Wcs.Location3_2', 'Int32'),
    ('Shuttle', 'Location3-3', '.Wcs.Location3_3', 'Int32'),
    ('Shuttle', 'Location3-4', '.Wcs.Location3_4', 'Int32'),
    ('Shuttle', 'Location3-5', '.Wcs.Location3_5', 'Int32'),
    ('Shuttle', 'PalletWeight', '.Wcs.PalletWeight', 'Int16'),
    ('Shuttle', 'Direction', '.Wcs.Direction', 'Int16'),
    ('Shuttle', 'UnitType', '.Wcs.UnitType', 'Int16'),
    ('Shuttle', 'Mode', '.Wcs.Mode', 'Int16'),
    ('Shuttle', 'NumberOfPallet', '.Wcs.NumberOfPallet', 'Int16'),
    ('Shuttle', 'PalletID', '.Wcs.PalletID', 'String'),
    ('Shuttle', 'Command', '.Wcs.Command', 'Int16')
) AS source (device_type, logical_key, tag_suffix, data_type)
ON (target.device_type = source.device_type AND target.logical_key = source.logical_key)
WHEN MATCHED THEN
    UPDATE SET tag_suffix = source.tag_suffix,
               data_type = source.data_type
WHEN NOT MATCHED THEN
    INSERT (device_type, logical_key, tag_suffix, data_type)
    VALUES (source.device_type, source.logical_key, source.tag_suffix, source.data_type);
GO

MERGE opc.opc_tag_mappings AS target
USING (VALUES
    ('Shuttle', 'Location1-1', '.TestWcs.Location1_1', 'Int32'),
    ('Shuttle', 'Location1-2', '.TestWcs.Location1_2', 'Int32'),
    ('Shuttle', 'Location1-3', '.TestWcs.Location1_3', 'Int32'),
    ('Shuttle', 'Location1-4', '.TestWcs.Location1_4', 'Int32'),
    ('Shuttle', 'Location1-5', '.TestWcs.Location1_5', 'Int32'),
    ('Shuttle', 'Location2-1', '.TestWcs.Location2_1', 'Int32'),
    ('Shuttle', 'Location2-2', '.TestWcs.Location2_2', 'Int32'),
    ('Shuttle', 'Location2-3', '.TestWcs.Location2_3', 'Int32'),
    ('Shuttle', 'Location2-4', '.TestWcs.Location2_4', 'Int32'),
    ('Shuttle', 'Location2-5', '.TestWcs.Location2_5', 'Int32'),
    ('Shuttle', 'Location3-1', '.TestWcs.Location3_1', 'Int32'),
    ('Shuttle', 'Location3-2', '.TestWcs.Location3_2', 'Int32'),
    ('Shuttle', 'Location3-3', '.TestWcs.Location3_3', 'Int32'),
    ('Shuttle', 'Location3-4', '.TestWcs.Location3_4', 'Int32'),
    ('Shuttle', 'Location3-5', '.TestWcs.Location3_5', 'Int32'),
    ('Shuttle', 'PalletWeight', '.TestWcs.PalletWeight', 'Int16'),
    ('Shuttle', 'Direction', '.TestWcs.Direction', 'Int16'),
    ('Shuttle', 'UnitType', '.TestWcs.UnitType', 'Int16'),
    ('Shuttle', 'Mode', '.TestWcs.Mode', 'Int16'),
    ('Shuttle', 'NumberOfPallet', '.TestWcs.NumberOfPallet', 'Int16'),
    ('Shuttle', 'PalletID', '.TestWcs.PalletID', 'String'),
    ('Shuttle', 'Command', '.TestWcs.Command', 'Int16')
) AS source (device_type, logical_key, tag_suffix, data_type)
ON (target.device_type = source.device_type AND target.logical_key = source.logical_key)
WHEN MATCHED THEN
    UPDATE SET tag_suffix = source.tag_suffix,
               data_type = source.data_type
WHEN NOT MATCHED THEN
    INSERT (device_type, logical_key, tag_suffix, data_type)
    VALUES (source.device_type, source.logical_key, source.tag_suffix, source.data_type);
GO