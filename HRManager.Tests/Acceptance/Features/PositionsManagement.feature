Feature: Positions management
  In order to maintain the organisation's job catalogue
  As an HR portal user
  I want to list, create, edit, delete, and restore positions

  Scenario: HR user creates a position
    Given an HR user with position write permission
    When the HR user creates a position named "Developer" described "Builds software" at level 2
    Then the position result is successful
    And the position list contains "Developer"

  Scenario: User without write permission cannot create a position
    Given a signed-in user with position read permission only
    When the HR user creates a position named "Developer" described "Builds software" at level 2
    Then the position result is forbidden
    And the position list is empty

  Scenario: HR user updates, deletes, and restores a position
    Given an HR user with position write and execute permissions
    And an existing position named "Developer"
    When the HR user updates the position to "Senior Developer" at level 3
    Then the position result is successful
    And the position list contains "Senior Developer"
    When the HR user deletes the position
    Then the position result is successful
    And the position list is empty
    When the HR user restores the position
    Then the position result is successful
    And the position list contains "Senior Developer"

  Scenario: Position list supports search and paging
    Given an HR user with position read permission
    And existing positions "Developer", "Designer", and "Manager"
    When the HR user searches positions for "De" on page 1 with page size 1
    Then the position result is successful
    And the position page has 1 item and 2 total

  Scenario: Invalid position input is rejected
    Given an HR user with position write permission
    When the HR user creates a position named "" described "" at level -1
    Then the position result fails validation
    And the position list is empty
