-- ============================================================
-- 工资管理信息系统 数据库初始化脚本 init.sql
-- 数据库：salary_ms   字符集：utf8mb4
-- 适用环境：MySQL 8.0
-- ============================================================
DROP DATABASE IF EXISTS salary_ms;
CREATE DATABASE salary_ms DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;
USE salary_ms;

-- ---------- 1. 部门表 ----------
CREATE TABLE dept (
  dept_id        CHAR(4)      NOT NULL COMMENT '部门编号',
  dept_name      VARCHAR(40)  NOT NULL COMMENT '部门名称',
  dept_head      CHAR(8)      NULL     COMMENT '部门负责人工号',
  parent_dept_id CHAR(4)      NULL     COMMENT '上级部门编号',
  PRIMARY KEY (dept_id)
) ENGINE=InnoDB COMMENT='部门信息表';

-- ---------- 2. 薪资标准表 ----------
CREATE TABLE salary_std (
  level_code  CHAR(2)       NOT NULL COMMENT '职级代码',
  level_name  VARCHAR(20)   NOT NULL COMMENT '职级名称',
  base_wage   DECIMAL(10,2) NOT NULL COMMENT '基本工资',
  post_wage   DECIMAL(10,2) NOT NULL COMMENT '岗位工资',
  perf_base   DECIMAL(10,2) NOT NULL COMMENT '绩效基数',
  meal_allow  DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '餐费补贴',
  traffic_allow DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '交通补贴',
  PRIMARY KEY (level_code)
) ENGINE=InnoDB COMMENT='薪资标准表';

-- ---------- 3. 员工表 ----------
CREATE TABLE employee (
  emp_id        CHAR(8)       NOT NULL COMMENT '员工工号',
  emp_name      VARCHAR(30)   NOT NULL COMMENT '姓名',
  gender        CHAR(2)       NULL     COMMENT '性别',
  birth         DATE          NULL     COMMENT '出生日期',
  idcard        CHAR(18)      NOT NULL COMMENT '身份证号',
  phone         CHAR(11)      NULL     COMMENT '手机号',
  dept_id       CHAR(4)       NOT NULL COMMENT '所属部门',
  post          VARCHAR(40)   NULL     COMMENT '岗位',
  job_level     CHAR(2)       NOT NULL COMMENT '职级',
  entry_date    DATE          NOT NULL COMMENT '入职日期',
  bank_name     VARCHAR(40)   NULL     COMMENT '开户银行',
  bank_account  VARCHAR(32)   NULL     COMMENT '工资卡号',
  social_base   DECIMAL(10,2) NOT NULL COMMENT '社保缴费基数',
  fund_rate     DECIMAL(5,2)  NOT NULL DEFAULT 7.00 COMMENT '个人公积金比例(%)',
  special_deduct DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '专项附加扣除(月)',
  emp_status    TINYINT       NOT NULL DEFAULT 1 COMMENT '状态 1在职 2试用 3离职 4退休',
  PRIMARY KEY (emp_id),
  UNIQUE KEY uk_emp_idcard (idcard),
  KEY idx_emp_dept (dept_id),
  KEY idx_emp_level (job_level),
  CONSTRAINT fk_emp_dept  FOREIGN KEY (dept_id)   REFERENCES dept (dept_id),
  CONSTRAINT fk_emp_level FOREIGN KEY (job_level) REFERENCES salary_std (level_code)
) ENGINE=InnoDB COMMENT='员工信息表';

ALTER TABLE dept
  ADD CONSTRAINT fk_dept_head FOREIGN KEY (dept_head) REFERENCES employee (emp_id),
  ADD CONSTRAINT fk_dept_parent FOREIGN KEY (parent_dept_id) REFERENCES dept (dept_id);

-- ---------- 4. 考勤表 ----------
CREATE TABLE attendance (
  att_id        BIGINT       NOT NULL AUTO_INCREMENT COMMENT '考勤流水号',
  emp_id        CHAR(8)      NOT NULL COMMENT '员工工号',
  att_month     CHAR(7)      NOT NULL COMMENT '考勤月份 yyyy-MM',
  work_days     DECIMAL(5,1) NOT NULL DEFAULT 21.75 COMMENT '实际出勤天数',
  leave_days    DECIMAL(5,1) NOT NULL DEFAULT 0 COMMENT '请假天数',
  absent_days   DECIMAL(5,1) NOT NULL DEFAULT 0 COMMENT '旷工天数',
  overtime_hours DECIMAL(6,1) NOT NULL DEFAULT 0 COMMENT '加班小时',
  late_times    INT          NOT NULL DEFAULT 0 COMMENT '迟到次数',
  perf_coef     DECIMAL(4,2) NOT NULL DEFAULT 1.00 COMMENT '绩效系数',
  PRIMARY KEY (att_id),
  UNIQUE KEY uk_att_emp_month (emp_id, att_month),
  CONSTRAINT fk_att_emp FOREIGN KEY (emp_id) REFERENCES employee (emp_id)
) ENGINE=InnoDB COMMENT='月度考勤表';

-- ---------- 5. 工资参数表 ----------
CREATE TABLE salary_param (
  param_key   VARCHAR(24)   NOT NULL COMMENT '参数代码',
  param_name  VARCHAR(30)   NOT NULL COMMENT '参数名称',
  param_value DECIMAL(12,4) NOT NULL COMMENT '参数值',
  remark      VARCHAR(100)  NULL     COMMENT '说明',
  PRIMARY KEY (param_key)
) ENGINE=InnoDB COMMENT='工资核算参数表';

-- ---------- 6. 个人所得税税率表 ----------
CREATE TABLE tax_rate (
  level_no    TINYINT       NOT NULL COMMENT '级数',
  lower_bound DECIMAL(12,2) NOT NULL COMMENT '级距下限(应纳税所得额)',
  upper_bound DECIMAL(12,2) NOT NULL COMMENT '级距上限',
  rate        DECIMAL(5,2)  NOT NULL COMMENT '税率(%)',
  quick_deduct DECIMAL(10,2) NOT NULL COMMENT '速算扣除数',
  PRIMARY KEY (level_no)
) ENGINE=InnoDB COMMENT='个人所得税税率表';

-- ---------- 7. 工资发放批次表 ----------
CREATE TABLE pay_batch (
  batch_id    CHAR(12)      NOT NULL COMMENT '批次号',
  pay_month   CHAR(7)       NOT NULL COMMENT '工资月份',
  emp_count   INT           NOT NULL DEFAULT 0 COMMENT '人数',
  total_gross DECIMAL(14,2) NOT NULL DEFAULT 0 COMMENT '应发合计',
  total_deduct DECIMAL(14,2) NOT NULL DEFAULT 0 COMMENT '扣款合计',
  total_net   DECIMAL(14,2) NOT NULL DEFAULT 0 COMMENT '实发合计',
  status      TINYINT       NOT NULL DEFAULT 1 COMMENT '1已核算 2已发放',
  create_user VARCHAR(30)   NULL     COMMENT '核算人',
  create_time DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '核算时间',
  pay_time    DATETIME      NULL     COMMENT '发放时间',
  PRIMARY KEY (batch_id),
  UNIQUE KEY uk_batch_month (pay_month)
) ENGINE=InnoDB COMMENT='工资发放批次表';

-- ---------- 8. 工资单明细表 ----------
CREATE TABLE payroll (
  pay_id       BIGINT        NOT NULL AUTO_INCREMENT COMMENT '工资单号',
  batch_id     CHAR(12)      NOT NULL COMMENT '所属批次',
  emp_id       CHAR(8)       NOT NULL COMMENT '员工工号',
  base_wage    DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '基本工资',
  post_wage    DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '岗位工资',
  perf_wage    DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '绩效工资',
  overtime_wage DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '加班工资',
  allowance    DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '补贴合计',
  gross_pay    DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '应发合计',
  social_ins   DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '社保个人部分',
  housing_fund DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '公积金个人部分',
  income_tax   DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '个人所得税',
  att_deduct   DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '考勤扣款',
  other_deduct DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '其他扣款',
  net_pay      DECIMAL(10,2) NOT NULL DEFAULT 0 COMMENT '实发工资',
  calc_time    DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '计算时间',
  PRIMARY KEY (pay_id),
  UNIQUE KEY uk_pay_batch_emp (batch_id, emp_id),
  KEY idx_pay_emp (emp_id),
  CONSTRAINT fk_pay_batch FOREIGN KEY (batch_id) REFERENCES pay_batch (batch_id),
  CONSTRAINT fk_pay_emp   FOREIGN KEY (emp_id)   REFERENCES employee (emp_id)
) ENGINE=InnoDB COMMENT='工资单明细表';

-- ---------- 9. 系统用户表 ----------
CREATE TABLE sys_user (
  user_name  VARCHAR(30)  NOT NULL COMMENT '登录账号',
  user_pwd   VARCHAR(64)  NOT NULL COMMENT 'SHA-256密码摘要',
  user_type  TINYINT      NOT NULL COMMENT '1管理员 2薪酬专员 3普通员工',
  emp_id     CHAR(8)      NULL     COMMENT '绑定工号',
  status     TINYINT      NOT NULL DEFAULT 1 COMMENT '1启用 0停用',
  PRIMARY KEY (user_name),
  UNIQUE KEY uk_user_emp (emp_id),
  CONSTRAINT fk_user_emp FOREIGN KEY (emp_id) REFERENCES employee (emp_id)
) ENGINE=InnoDB COMMENT='系统用户表';

-- ---------- 10. 操作日志表 ----------
CREATE TABLE op_log (
  log_id    BIGINT       NOT NULL AUTO_INCREMENT COMMENT '日志编号',
  user_name VARCHAR(30)  NOT NULL COMMENT '操作人',
  action    VARCHAR(40)  NOT NULL COMMENT '操作类型',
  detail    VARCHAR(200) NULL     COMMENT '操作内容',
  log_time  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '操作时间',
  PRIMARY KEY (log_id)
) ENGINE=InnoDB COMMENT='操作日志表';

-- ============================================================
-- 基础数据
-- ============================================================
INSERT INTO dept (dept_id, dept_name, dept_head, parent_dept_id) VALUES
('D001','总经理办公室',NULL,NULL),
('D002','人力资源部',NULL,NULL),
('D003','财务部',NULL,NULL),
('D004','技术研发部',NULL,NULL),
('D005','市场销售部',NULL,NULL);

INSERT INTO salary_std VALUES
('L1','高层管理',12000.00,8000.00,6000.00,300.00,800.00),
('L2','部门经理',8000.00,5000.00,4000.00,300.00,600.00),
('L3','业务主管',6000.00,3500.00,3000.00,300.00,500.00),
('L4','专业岗',  4500.00,2500.00,2500.00,300.00,400.00),
('L5','一般岗',  3500.00,1800.00,1800.00,300.00,300.00),
('L6','辅助岗',  2800.00,1200.00,1200.00,300.00,200.00);

INSERT INTO employee (emp_id,emp_name,gender,birth,idcard,phone,dept_id,post,job_level,entry_date,bank_name,bank_account,social_base,fund_rate,special_deduct,emp_status) VALUES
('E001','张海涛','男','1980-03-12','440402198003120011','13902880101','D001','总经理','L1','2015-06-01','中国建设银行珠海分行','6217001234567801',20000.00,7.00,2000.00,1),
('E002','李静雯','女','1985-11-05','440402198511050022','13902880102','D002','人力资源部经理','L2','2016-03-15','中国工商银行珠海分行','6222021234567802',13000.00,7.00,1000.00,1),
('E003','王振国','男','1983-07-20','440402198307200033','13902880103','D003','财务部经理','L2','2016-09-01','中国银行珠海分行','6216611234567803',13000.00,7.00,2000.00,1),
('E004','陈立恒','男','1986-02-18','440402198602180044','13902880104','D004','技术研发总监','L2','2017-04-10','中国建设银行珠海分行','6217001234567804',13000.00,7.00,1000.00,1),
('E005','赵敏','女','1987-09-30','440402198709300055','13902880105','D005','市场销售部经理','L2','2017-08-20','招商银行珠海分行','6214831234567805',13000.00,7.00,1000.00,1),
('E006','刘子墨','男','1993-05-14','440402199305140066','13902880106','D002','薪酬绩效专员','L4','2019-07-01','中国工商银行珠海分行','6222021234567806',7000.00,7.00,0.00,1),
('E007','周雅婷','女','1994-10-08','440402199410080077','13902880107','D003','会计','L4','2019-09-02','中国银行珠海分行','6216611234567807',7000.00,7.00,1000.00,1),
('E008','吴峻峰','男','1996-01-25','440402199601250088','13902880108','D003','出纳','L5','2020-03-16','中国农业银行珠海分行','6228481234567808',5300.00,7.00,0.00,1),
('E009','郑思远','男','1995-08-09','440402199508090099','13902880109','D004','软件工程师','L4','2018-07-16','招商银行珠海分行','6214831234567809',7000.00,7.00,2000.00,1),
('E010','孙可欣','女','1996-04-22','440402199604220100','13902880110','D004','软件工程师','L4','2019-07-01','中国建设银行珠海分行','6217001234567810',7000.00,7.00,1000.00,1),
('E011','马文博','男','1997-12-03','440402199712030111','13902880111','D004','测试工程师','L5','2021-07-05','中国工商银行珠海分行','6222021234567811',5300.00,7.00,0.00,1),
('E012','何雨桐','女','1994-06-17','440402199406170122','13902880112','D004','产品经理','L4','2019-11-18','中国银行珠海分行','6216611234567812',7000.00,7.00,1000.00,1),
('E013','林嘉豪','男','1992-03-28','440402199203280133','13902880113','D005','销售主管','L3','2018-05-07','招商银行珠海分行','6214831234567813',9500.00,7.00,2000.00,1),
('E014','黄诗涵','女','1998-09-11','440402199809110144','13902880114','D005','销售代表','L5','2022-07-04','中国农业银行珠海分行','6228481234567814',5300.00,7.00,0.00,1),
('E015','徐子昂','男','1997-02-06','440402199702060155','13902880115','D005','销售代表','L5','2022-09-01','中国建设银行珠海分行','6217001234567815',5300.00,7.00,0.00,1),
('E016','罗建国','男','1979-12-24','440402197912240166','13902880116','D001','行政主管','L4','2015-09-01','中国工商银行珠海分行','6222021234567816',7000.00,7.00,2000.00,1),
('E017','谢文静','女','1999-05-30','440402199905300177','13902880117','D001','行政助理','L6','2023-03-06','中国银行珠海分行','6216611234567817',4000.00,7.00,0.00,1),
('E018','高天宇','男','2000-08-15','440402200008150188','13902880118','D004','见习工程师','L6','2025-07-01','招商银行珠海分行','6214831234567818',4000.00,7.00,0.00,2);

UPDATE dept SET dept_head='E001' WHERE dept_id='D001';
UPDATE dept SET dept_head='E002' WHERE dept_id='D002';
UPDATE dept SET dept_head='E003' WHERE dept_id='D003';
UPDATE dept SET dept_head='E004' WHERE dept_id='D004';
UPDATE dept SET dept_head='E005' WHERE dept_id='D005';

INSERT INTO salary_param VALUES
('SOCIAL_RATE','社保个人比例(%)',10.5000,'养老8%+医疗2%+失业0.5%'),
('FUND_DEFAULT','公积金默认比例(%)',7.0000,'单位与个人同比例'),
('TAX_THRESHOLD','个税起征点(元/月)',5000.0000,'2019年起综合所得减除费用标准'),
('OT_RATE','加班工资系数',1.5000,'工作日加班按1.5倍'),
('LATE_FEE','迟到扣款(元/次)',20.0000,'每次迟到扣款金额'),
('LEAVE_RATE','事假扣款系数',0.5000,'按日工资的50%扣款'),
('WORK_DAYS','月计薪天数',21.7500,'(365-104)/12');

INSERT INTO tax_rate VALUES
(1,0.00,3000.00,3.00,0.00),
(2,3000.00,12000.00,10.00,210.00),
(3,12000.00,25000.00,20.00,1410.00),
(4,25000.00,35000.00,25.00,2660.00),
(5,35000.00,55000.00,30.00,4410.00),
(6,55000.00,80000.00,35.00,7160.00),
(7,80000.00,99999999.99,45.00,15160.00);

-- 登录账号：密码统一为 123456（SHA-256 摘要见下），由程序校验
-- admin/123456 管理员；hr01/123456 薪酬专员；其余为普通员工自助账号
INSERT INTO sys_user (user_name,user_pwd,user_type,emp_id,status) VALUES
('admin','8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92',1,NULL,1),
('hr01','8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92',2,'E006',1),
('E001','8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92',3,'E001',1),
('E009','8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92',3,'E009',1),
('E013','8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92',3,'E013',1),
('E017','8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92',3,'E017',1);

-- 2026 年 10、11 月月度考勤数据
INSERT INTO attendance (emp_id,att_month,work_days,leave_days,absent_days,overtime_hours,late_times,perf_coef) VALUES
('E001','2026-10',21.5,0.5,0,0.0,0,1.10),('E002','2026-10',22.0,0,0,4.0,0,1.05),
('E003','2026-10',21.0,1.0,0,2.0,1,1.00),('E004','2026-10',22.0,0,0,10.0,0,1.05),
('E005','2026-10',21.5,0.5,0,6.0,0,1.08),('E006','2026-10',22.0,0,0,2.0,0,1.00),
('E007','2026-10',21.5,0.5,0,0.0,1,1.00),('E008','2026-10',21.0,1.0,0,0.0,0,0.98),
('E009','2026-10',20.0,2.0,0,18.0,0,1.10),('E010','2026-10',22.0,0,0,12.0,0,1.05),
('E011','2026-10',21.5,0.5,0,4.0,1,0.95),('E012','2026-10',22.0,0,0,6.0,0,1.02),
('E013','2026-10',21.0,1.0,0,8.0,0,1.15),('E014','2026-10',22.0,0,0,3.0,1,1.00),
('E015','2026-10',21.5,0.5,0,5.0,0,0.92),('E016','2026-10',22.0,0,0,0.0,0,1.00),
('E017','2026-10',21.5,0.5,0,0.0,2,0.96),('E018','2026-10',21.0,1.0,0,0.0,0,0.90),
('E001','2026-11',22.0,0,0,0.0,0,1.12),('E002','2026-11',21.5,0.5,0,5.0,0,1.06),
('E003','2026-11',22.0,0,0,3.0,0,1.00),('E004','2026-11',21.0,0,1.0,12.0,0,1.05),
('E005','2026-11',22.0,0,0,8.0,0,1.10),('E006','2026-11',22.0,0,0,2.0,0,1.00),
('E007','2026-11',21.5,0.5,0,0.0,0,1.02),('E008','2026-11',22.0,0,0,0.0,1,1.00),
('E009','2026-11',21.0,1.0,0,20.0,0,1.12),('E010','2026-11',22.0,0,0,10.0,0,1.08),
('E011','2026-11',22.0,0,0,6.0,0,0.98),('E012','2026-11',21.5,0.5,0,4.0,0,1.05),
('E013','2026-11',21.0,1.0,0,10.0,0,1.18),('E014','2026-11',22.0,0,0,2.0,0,1.02),
('E015','2026-11',21.0,1.0,0,6.0,1,0.95),('E016','2026-11',22.0,0,0,0.0,0,1.00),
('E017','2026-11',21.0,1.0,0,1.0,1,0.98),('E018','2026-11',22.0,0,0,2.0,0,0.95);

-- 初始操作日志
INSERT INTO op_log (user_name,action,detail) VALUES
('system','初始化','创建 salary_ms 数据库并导入基础数据');
