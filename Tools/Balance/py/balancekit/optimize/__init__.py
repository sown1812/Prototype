"""G5 – Tối ưu tham số (AUTO_BALANCE.md §5.3): greedy có hãm, CMA-ES, tối ưu Bayes; cùng hàm lỗi, cùng ngân sách (số ván mô phỏng)."""
from .balance import DEFAULT_CFG, OPTIMIZERS, Acceptance, BalanceResult, Criterion, accept, balance, write_outputs
from .greedy import OptResult, run_greedy
from .objective import DEFAULTS, BudgetExhausted, Eval, Objective, main_term, severity, sys_penalty
from .search import CMAES, GP, Space, run_bayes, run_cmaes

__all__ = ["DEFAULT_CFG", "OPTIMIZERS", "Acceptance", "BalanceResult", "Criterion", "accept", "balance", "write_outputs",
           "OptResult", "run_greedy", "DEFAULTS", "BudgetExhausted", "Eval", "Objective", "main_term", "severity", "sys_penalty",
           "CMAES", "GP", "Space", "run_bayes", "run_cmaes"]
